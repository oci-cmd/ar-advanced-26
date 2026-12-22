// FILE: Assets/Scripts/ARNonARCoreFallback.cs
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Auto-Fallback 3-Tier untuk perangkat Android Non-ARCore & tanpa Giroskop hardware (misal realme C53):
/// Tier 1: ARCore SLAM (jika perangkat mendukung Google ARCore)
/// Tier 2: WebCamTexture Kamera Belakang + Gyroscope (dengan verifikasi data sensor live) + Lantai Virtual
/// Tier 3: WebCamTexture Kamera Belakang + Accelerometer Tilt (Pitch/Roll) & Touch-Drag Yaw + Lantai Virtual
/// </summary>
public class ARNonARCoreFallback : MonoBehaviour
{
    public static bool IsFallbackActive { get; private set; }
    public static string FallbackModeLabel { get; private set; } = "Checking";
    public static int FallbackPlaneCount { get; private set; } = 0;
    public static WebCamTexture ActiveWebCam { get; private set; }
    public static float CurrentGForce { get; private set; } = 1.0f;
    public static float MotionDeltaG { get; private set; } = 0.0f;
    public static Vector3 ActiveCameraEuler { get; private set; } = Vector3.zero;

    [Header("Konfigurasi Fallback")]
    [Tooltip("Waktu tunggu deteksi ARCore sebelum beralih ke WebCam Fallback (detik)")]
    public float arCheckTimeout = 2.5f;

    [Tooltip("Material lantai transparan (opsional untuk P3 ShadowReceiver)")]
    public Material shadowFloorMaterial;

    [Tooltip("Tampilkan visual lantai semi-transparan jika tidak memakai shadowFloorMaterial")]
    public bool showFloorPlaneVisual = true;

    [Tooltip("Buat objek lantai virtual fallback untuk Raycast/Bayangan")]
    public bool createFallbackFloor = true;

    private ARSession _arSession;
    private Camera _mainCam;
    private WebCamTexture _webCamTex;
    private RawImage _bgRawImage;
    private RectTransform _bgCanvasRt;
    private GameObject _bgCameraGo;
    private GameObject _bgCanvasGo;
    private GameObject _floorGo;

    private bool _useGyro = false;
    private bool _gyroVerified = false;
    private bool _hasInitialRawGyro = false;
    private Quaternion _firstRawGyro = Quaternion.identity;
    private Quaternion _gyroInitialInv = Quaternion.identity;
    private bool _gyroCalibrated = false;
    private float _gyroCheckElapsed = 0f;

    private float _yawOffset = 0f;
    private float _pitchTouchOffset = 0f;
    private Vector2 _lastTouchPos;
    private bool _isDragging = false;

    private Vector3 _smoothedAcc = new Vector3(0f, -1f, 0f);
    private Vector3 _prevRawAcc = new Vector3(0f, -1f, 0f);
    private bool _accInitialized = false;

    private const int FallbackBgLayer = 30;

    void Awake()
    {
        IsFallbackActive = false;
        FallbackModeLabel = "Checking";
        FallbackPlaneCount = 0;
        ActiveWebCam = null;
        CurrentGForce = 1.0f;
        MotionDeltaG = 0.0f;
        ActiveCameraEuler = Vector3.zero;

        _arSession = FindObjectOfType<ARSession>();
        if (_arSession != null)
        {
            // Cegah popup Google Play Store 'Perangkat Anda tidak kompatibel' di HP non-ARCore
            _arSession.attemptUpdate = false;
        }
    }

    IEnumerator Start()
    {
        float elapsed = 0f;
        while (elapsed < arCheckTimeout)
        {
            var st = ARSession.state;
            if (st == ARSessionState.SessionTracking)
            {
                IsFallbackActive = false;
                FallbackModeLabel = "ARCore (Native 6-DoF)";
                yield break;
            }
            if (st == ARSessionState.Unsupported || st == ARSessionState.NeedsInstall)
            {
                break;
            }
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (ARSession.state == ARSessionState.SessionTracking || ARSession.state == ARSessionState.SessionInitializing)
        {
            IsFallbackActive = false;
            FallbackModeLabel = "ARCore (Native 6-DoF)";
            yield break;
        }

        yield return ActivateFallbackRoutine();
    }

    private IEnumerator ActivateFallbackRoutine()
    {
        IsFallbackActive = true;

        // 1. Matikan komponen ARCore agar tidak menimpa kamera atau layar hitam
        if (_arSession != null) _arSession.enabled = false;

        var planeMgr = FindObjectOfType<ARPlaneManager>();
        if (planeMgr != null) planeMgr.enabled = false;

        var pcMgr = FindObjectOfType<ARPointCloudManager>();
        if (pcMgr != null) pcMgr.enabled = false;

        var rayMgr = FindObjectOfType<ARRaycastManager>();
        if (rayMgr != null) rayMgr.enabled = false;

        _mainCam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
        if (_mainCam != null)
        {
            var camMgr = _mainCam.GetComponent<ARCameraManager>();
            if (camMgr != null) camMgr.enabled = false;

            var camBg = _mainCam.GetComponent<ARCameraBackground>();
            if (camBg != null) camBg.enabled = false;

            var poseDriver = _mainCam.GetComponent<TrackedPoseDriver>();
            if (poseDriver != null) poseDriver.enabled = false;

            _mainCam.clearFlags = CameraClearFlags.Depth;
            _mainCam.depth = 0f;
            _mainCam.cullingMask &= ~(1 << FallbackBgLayer);
            _mainCam.transform.localPosition = Vector3.zero;
        }

        // 2. Minta izin kamera Android bila belum diizinkan
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
            float waitPerm = 0f;
            while (!Permission.HasUserAuthorizedPermission(Permission.Camera) && waitPerm < 8f)
            {
                waitPerm += Time.unscaledDeltaTime;
                yield return null;
            }
        }
#endif

        // 3. Setup kamera background live WebCamTexture
        SetupBackgroundCameraAndCanvas();
        StartBackWebCam();

        // 4. Setup lantai fallback untuk TapToPlace & Bayangan
        if (createFallbackFloor)
        {
            SetupFallbackFloor();
        }

        // 5. Cek Gyroscope dengan verifikasi aktif di Update(); siapkan Accelerometer sebagai cadangan instan
        if (SystemInfo.supportsGyroscope)
        {
            _useGyro = true;
            _gyroVerified = false;
            _gyroCheckElapsed = 0f;
            Input.gyro.enabled = true;
            FallbackModeLabel = "Fallback_Gyro+WebCam";
        }
        else
        {
            _useGyro = false;
            FallbackModeLabel = "Fallback_AccelTilt+WebCam";
        }

        Debug.Log("[ARFallback] Aktif: " + FallbackModeLabel);
    }

    private void SetupBackgroundCameraAndCanvas()
    {
        _bgCameraGo = new GameObject("Fallback_BgCamera");
        var bgCam = _bgCameraGo.AddComponent<Camera>();
        bgCam.clearFlags = CameraClearFlags.SolidColor;
        bgCam.backgroundColor = Color.black;
        bgCam.depth = -10f;
        bgCam.cullingMask = 1 << FallbackBgLayer;
        bgCam.orthographic = true;

        _bgCanvasGo = new GameObject("Fallback_BgCanvas", typeof(Canvas));
        _bgCanvasGo.layer = FallbackBgLayer;
        _bgCanvasRt = _bgCanvasGo.GetComponent<RectTransform>();
        var canvas = _bgCanvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = bgCam;
        canvas.planeDistance = 50f;

        var imgGo = new GameObject("WebCamFeed", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        imgGo.layer = FallbackBgLayer;
        imgGo.transform.SetParent(_bgCanvasGo.transform, false);

        var rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1080f, 1920f);

        _bgRawImage = imgGo.GetComponent<RawImage>();
        _bgRawImage.color = Color.white;
        _bgRawImage.raycastTarget = false;
    }

    private void StartBackWebCam()
    {
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices == null || devices.Length == 0)
        {
            Debug.LogWarning("[ARFallback] Tidak ada kamera terdeteksi.");
            return;
        }

        string chosenName = devices[0].name;
        for (int i = 0; i < devices.Length; i++)
        {
            if (!devices[i].isFrontFacing)
            {
                chosenName = devices[i].name;
                break;
            }
        }

        _webCamTex = new WebCamTexture(chosenName, 1280, 720, 30);
        _bgRawImage.texture = _webCamTex;
        _webCamTex.Play();
        ActiveWebCam = _webCamTex;
    }

    private void SetupFallbackFloor()
    {
        _floorGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        _floorGo.name = "Fallback_FloorPlane";
        _floorGo.transform.position = new Vector3(0f, -0.55f, 1.0f);
        _floorGo.transform.localScale = new Vector3(1.2f, 1f, 1.2f);

        var mr = _floorGo.GetComponent<MeshRenderer>();
        if (shadowFloorMaterial != null)
        {
            mr.sharedMaterial = shadowFloorMaterial;
            mr.receiveShadows = true;
        }
        else if (showFloorPlaneVisual)
        {
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(0.18f, 0.78f, 0.95f, 0.08f);
            mr.sharedMaterial = mat;
            mr.receiveShadows = false;
        }
        else
        {
            mr.enabled = false;
        }

        FallbackPlaneCount = 1;
    }

    void Update()
    {
        SampleAccelerometerMotion();

        if (!IsFallbackActive)
        {
            if (_mainCam != null)
            {
                ActiveCameraEuler = _mainCam.transform.eulerAngles;
            }
            return;
        }

        UpdateWebCamOrientation();
        UpdateCameraOrientation();
    }

    private void SampleAccelerometerMotion()
    {
        Vector3 acc = Input.acceleration;
        if (!_accInitialized)
        {
            _smoothedAcc = acc;
            _prevRawAcc = acc;
            _accInitialized = true;
        }

        CurrentGForce = acc.magnitude;
        float instDelta = (acc - _prevRawAcc).magnitude;
        MotionDeltaG = Mathf.Lerp(MotionDeltaG, instDelta, Time.unscaledDeltaTime * 12f);
        _prevRawAcc = acc;
        _smoothedAcc = Vector3.Lerp(_smoothedAcc, acc, Time.unscaledDeltaTime * 8f);
    }

    private void UpdateWebCamOrientation()
    {
        if (_webCamTex == null || !_webCamTex.isPlaying || _webCamTex.width <= 16) return;
        if (_bgRawImage == null || _bgCanvasRt == null) return;

        int rot = _webCamTex.videoRotationAngle;
        RectTransform rt = _bgRawImage.rectTransform;
        rt.localEulerAngles = new Vector3(0f, 0f, -rot);

        float cw = _bgCanvasRt.rect.width;
        float ch = _bgCanvasRt.rect.height;
        if (cw < 1f || ch < 1f)
        {
            cw = Screen.width;
            ch = Screen.height;
        }

        float texW = _webCamTex.width;
        float texH = _webCamTex.height;
        float texAspect = texW / texH;

        // Pastikan gambar setelah dirotasi menutupi 100% kanvas tanpa bar hitam/teal
        if (rot == 90 || rot == 270)
        {
            float targetH = Mathf.Max(cw, ch / texAspect);
            float targetW = targetH * texAspect;
            rt.sizeDelta = new Vector2(targetW, targetH);
        }
        else
        {
            float targetW = Mathf.Max(cw, ch * texAspect);
            float targetH = targetW / texAspect;
            rt.sizeDelta = new Vector2(targetW, targetH);
        }

        float scaleY = _webCamTex.videoVerticallyMirrored ? -1f : 1f;
        _bgRawImage.uvRect = new Rect(0f, scaleY < 0f ? 1f : 0f, 1f, scaleY);
    }

    private void UpdateCameraOrientation()
    {
        if (_mainCam == null) return;

        // Cek apakah Gyroscope benar-benar menghasilkan quaternion non-nol yang berubah
        if (_useGyro)
        {
            Quaternion g = Input.gyro.attitude;
            float sqrMag = g.x * g.x + g.y * g.y + g.z * g.z + g.w * g.w;
            bool validQuat = sqrMag > 0.001f;

            if (validQuat)
            {
                if (!_hasInitialRawGyro)
                {
                    _firstRawGyro = g;
                    _hasInitialRawGyro = true;
                }
                else if (Quaternion.Angle(g, _firstRawGyro) > 0.15f || Input.gyro.rotationRateUnbiased.sqrMagnitude > 0.0005f)
                {
                    _gyroVerified = true;
                }
            }

            if (_gyroVerified)
            {
                Quaternion unityRot = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(g.x, g.y, -g.z, -g.w);
                if (!_gyroCalibrated)
                {
                    _gyroInitialInv = Quaternion.Inverse(unityRot);
                    _gyroCalibrated = true;
                }
                _mainCam.transform.localRotation = _gyroInitialInv * unityRot;
                ActiveCameraEuler = _mainCam.transform.eulerAngles;
                return;
            }

            _gyroCheckElapsed += Time.unscaledDeltaTime;
            if (_gyroCheckElapsed > 1.5f)
            {
                // Pada perangkat tanpa gyro hardware (virtual gyro macet di 0), otomatis pindah ke Accelerometer+Touch
                _useGyro = false;
                FallbackModeLabel = "Fallback_AccelTilt+WebCam";
                Debug.Log("[ARFallback] Gyro statis/tidak aktif, beralih ke " + FallbackModeLabel);
            }
        }

        // Tier 3 (Accelerometer Tilt + Touch Drag Yaw) — berjalan di semua HP Android
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
            if (!overUi)
            {
                if (t.phase == TouchPhase.Began)
                {
                    _lastTouchPos = t.position;
                    _isDragging = true;
                }
                else if (t.phase == TouchPhase.Moved && _isDragging)
                {
                    Vector2 delta = t.position - _lastTouchPos;
                    _lastTouchPos = t.position;
                    _yawOffset += delta.x * 0.18f;
                    _pitchTouchOffset = Mathf.Clamp(_pitchTouchOffset - delta.y * 0.10f, -25f, 25f);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _isDragging = false;
                }
            }
        }

        // Hitung kemiringan fisik HP dari gaya gravitasi accelerometer
        float accPitch = 0f;
        float accRoll = 0f;
        if (_smoothedAcc.sqrMagnitude > 0.05f)
        {
            accPitch = Mathf.Atan2(-_smoothedAcc.z, -_smoothedAcc.y) * Mathf.Rad2Deg;
            accRoll = Mathf.Atan2(_smoothedAcc.x, -_smoothedAcc.y) * Mathf.Rad2Deg;
        }

        float finalPitch = Mathf.Clamp(accPitch + _pitchTouchOffset, -55f, 70f);
        float finalRoll = Mathf.Clamp(-accRoll * 0.6f, -25f, 25f);
        Quaternion targetRot = Quaternion.Euler(finalPitch, _yawOffset, finalRoll);
        _mainCam.transform.localRotation = Quaternion.Slerp(_mainCam.transform.localRotation, targetRot, Time.deltaTime * 10f);
        ActiveCameraEuler = _mainCam.transform.eulerAngles;
    }

    void OnDestroy()
    {
        if (_webCamTex != null && _webCamTex.isPlaying)
        {
            _webCamTex.Stop();
        }
        ActiveWebCam = null;
        IsFallbackActive = false;
    }
}
