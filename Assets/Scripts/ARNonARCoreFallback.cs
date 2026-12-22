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
/// Auto-Fallback 3-Tier untuk perangkat Android Non-ARCore & tanpa Giroskop (misal realme C53):
/// Tier 1: ARCore SLAM (jika perangkat mendukung Google ARCore)
/// Tier 2: WebCamTexture Kamera Belakang + Gyroscope + Lantai Virtual Fallback
/// Tier 3: WebCamTexture Kamera Belakang + Accelerometer Tilt & Touch-Drag + Lantai Virtual Fallback
/// </summary>
public class ARNonARCoreFallback : MonoBehaviour
{
    public static bool IsFallbackActive { get; private set; }
    public static string FallbackModeLabel { get; private set; } = "Checking";
    public static int FallbackPlaneCount { get; private set; } = 0;

    [Header("Konfigurasi Fallback")]
    [Tooltip("Waktu tunggu deteksi ARCore sebelum beralih ke WebCam Fallback (detik)")]
    public float arCheckTimeout = 2.5f;

    [Tooltip("Material opsional untuk lantai fallback (misal M_ShadowPlane di P3/Tugas 2)")]
    public Material shadowFloorMaterial;

    [Tooltip("Tampilkan visual lantai semi-transparan jika tidak memakai shadowFloorMaterial")]
    public bool showFloorPlaneVisual = true;

    [Tooltip("Buat objek lantai virtual fallback untuk Raycast/Bayangan")]
    public bool createFallbackFloor = true;

    private ARSession _arSession;
    private Camera _mainCam;
    private WebCamTexture _webCamTex;
    private RawImage _bgRawImage;
    private AspectRatioFitter _aspectFitter;
    private GameObject _bgCameraGo;
    private GameObject _bgCanvasGo;
    private GameObject _floorGo;

    private bool _useGyro = false;
    private Quaternion _gyroInitialInv = Quaternion.identity;
    private bool _gyroCalibrated = false;
    private float _yawOffset = 0f;
    private float _pitchOffset = 8f;
    private Vector2 _lastTouchPos;
    private bool _isDragging = false;
    private const int FallbackBgLayer = 30;

    void Awake()
    {
        IsFallbackActive = false;
        FallbackModeLabel = "Checking";
        FallbackPlaneCount = 0;

        _arSession = FindObjectOfType<ARSession>();
        if (_arSession != null)
        {
            // KRITIS: cegah popup Google Play Store 'Perangkat Anda tidak kompatibel' di HP non-ARCore
            _arSession.attemptUpdate = false;
        }
    }

    IEnumerator Start()
    {
        // Beri waktu ARSession memeriksa ketersediaan ARCore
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
            _mainCam.transform.localRotation = Quaternion.Euler(_pitchOffset, 0f, 0f);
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

        // 5. Pilih Tier 2 (Gyroscope) atau Tier 3 (Accelerometer + Touch Drag)
        if (SystemInfo.supportsGyroscope)
        {
            _useGyro = true;
            Input.gyro.enabled = true;
            FallbackModeLabel = "Fallback_Gyro+WebCam";
        }
        else
        {
            _useGyro = false;
            FallbackModeLabel = "Fallback_AccelTouch+WebCam";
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
        var canvas = _bgCanvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = bgCam;
        canvas.planeDistance = 50f;

        var imgGo = new GameObject("WebCamFeed", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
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

        _aspectFitter = imgGo.GetComponent<AspectRatioFitter>();
        _aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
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
            mat.color = new Color(0.18f, 0.78f, 0.95f, 0.18f);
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
        if (!IsFallbackActive) return;

        UpdateWebCamOrientation();
        UpdateCameraOrientation();
    }

    private void UpdateWebCamOrientation()
    {
        if (_webCamTex == null || !_webCamTex.isPlaying || _webCamTex.width <= 16) return;

        int rot = _webCamTex.videoRotationAngle;
        _bgRawImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, -rot);

        float w = _webCamTex.width;
        float h = _webCamTex.height;
        float ratio = (rot == 90 || rot == 270) ? (h / w) : (w / h);
        if (_aspectFitter != null && ratio > 0.01f)
        {
            _aspectFitter.aspectRatio = ratio;
        }

        float scaleY = _webCamTex.videoVerticallyMirrored ? -1f : 1f;
        _bgRawImage.uvRect = new Rect(0f, scaleY < 0f ? 1f : 0f, 1f, scaleY);
    }

    private void UpdateCameraOrientation()
    {
        if (_mainCam == null) return;

        if (_useGyro)
        {
            Quaternion g = Input.gyro.attitude;
            Quaternion unityRot = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(g.x, g.y, -g.z, -g.w);
            if (!_gyroCalibrated)
            {
                _gyroInitialInv = Quaternion.Inverse(unityRot);
                _gyroCalibrated = true;
            }
            _mainCam.transform.localRotation = _gyroInitialInv * unityRot;
            return;
        }

        // Tier 3 (Tanpa Giroskop, misal realme C53): sentuh-geser kamera + kemiringan akselerometer ringan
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
                    _yawOffset += delta.x * 0.15f;
                    _pitchOffset = Mathf.Clamp(_pitchOffset - delta.y * 0.12f, -35f, 45f);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _isDragging = false;
                }
            }
        }

        Vector3 acc = Input.acceleration;
        float tiltRoll = Mathf.Clamp(-acc.x * 8f, -10f, 10f);
        Quaternion targetRot = Quaternion.Euler(_pitchOffset, _yawOffset, tiltRoll);
        _mainCam.transform.localRotation = Quaternion.Slerp(_mainCam.transform.localRotation, targetRot, Time.deltaTime * 10f);
    }

    void OnDestroy()
    {
        if (_webCamTex != null && _webCamTex.isPlaying)
        {
            _webCamTex.Stop();
        }
        IsFallbackActive = false;
    }
}
