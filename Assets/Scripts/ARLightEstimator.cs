// FILE: ARLightEstimator.cs
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

// Memastikan skrip terpasang pada objek yang memiliki Directional Light
[RequireComponent(typeof(Light))]
public class ARLightEstimator : MonoBehaviour
{
    [Header("Referensi AR Camera Manager")]
    [Tooltip("Tarik Main Camera AR di bawah XR Origin ke kolom ini")]
    public ARCameraManager arCameraManager;

    [Header("Pengaturan Estimasi Cahaya Fallback (Non-ARCore)")]
    [Tooltip("Tampilkan HUD mini P3 & tombol cepat Uji Oklusi Belakang Tiang")]
    public bool showP3StatusHud = true;

    private Light _directionalLight;
    private TapToPlaceObject _tapToPlace;
    private Text _hudText;
    private Text _btnText;

    private Color32[] _pixelBuffer;
    private float _sampleTimer = 0f;
    private float _measuredBrightness = 0.7f;
    private Color _measuredTint = Color.white;
    private bool _isBehindPillar = false;

    void Awake()
    {
        _directionalLight = GetComponent<Light>();
        _tapToPlace = FindObjectOfType<TapToPlaceObject>();

        // Pertajam bayangan untuk objek kalibrasi skala 10 cm (0.1 m)
        if (_directionalLight != null)
        {
            _directionalLight.shadows = LightShadows.Soft;
            _directionalLight.shadowBias = 0.004f;
            _directionalLight.shadowNormalBias = 0.015f;
        }

        SetupOcclusionIndicatorAndCollider();
        if (showP3StatusHud)
        {
            CreateP3OverlayHud();
        }
    }

    private void SetupOcclusionIndicatorAndCollider()
    {
        GameObject pillar = GameObject.Find("Occlusion_Cylinder");
        if (pillar == null) return;

        // Matikan collider tiang tak kasat mata agar Tap Raycast tembus ke lantai di belakang tiang
        var col = pillar.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }

        // Tambahkan cincin penanda lantai oranye di kaki tiang (y = -0.545) agar mahasiswa tahu posisi tiang
        if (GameObject.Find("Occlusion_FloorRing") == null)
        {
            var ringGo = new GameObject("Occlusion_FloorRing");
            var lr = ringGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.startWidth = 0.012f;
            lr.endWidth = 0.012f;
            lr.positionCount = 36;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Standard");
            var mat = new Material(sh);
            mat.color = new Color(1.0f, 0.55f, 0.12f, 0.92f);
            lr.sharedMaterial = mat;

            Vector3 c = pillar.transform.position;
            float radius = pillar.transform.localScale.x * 0.52f;
            float floorY = -0.544f;
            for (int i = 0; i < 36; i++)
            {
                float ang = i * Mathf.PI * 2f / 36f;
                lr.SetPosition(i, new Vector3(c.x + Mathf.Cos(ang) * radius, floorY, c.z + Mathf.Sin(ang) * radius));
            }
        }
    }

    private void CreateP3OverlayHud()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        if (FindObjectOfType<Canvas>() != null && GameObject.Find("P3_HudText") != null) return;

        var canvasGo = new GameObject("P3_OverlayCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);

        // Panel status atas (SafeArea)
        var panelGo = new GameObject("P3_HudPanel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(canvasGo.transform, false);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 1f);
        panelRt.anchorMax = new Vector2(1f, 1f);
        panelRt.pivot = new Vector2(0.5f, 1f);
        panelRt.anchoredPosition = new Vector2(0f, -64f);
        panelRt.sizeDelta = new Vector2(-48f, 225f);
        panelGo.GetComponent<Image>().color = new Color(0.05f, 0.10f, 0.18f, 0.78f);

        var textGo = new GameObject("P3_HudText", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(panelGo.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(20f, 12f);
        textRt.offsetMax = new Vector2(-20f, -12f);
        _hudText = textGo.GetComponent<Text>();
        _hudText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        _hudText.fontSize = 25;
        _hudText.resizeTextForBestFit = true;
        _hudText.resizeTextMinSize = 18;
        _hudText.resizeTextMaxSize = 27;
        _hudText.color = Color.white;
        _hudText.alignment = TextAnchor.UpperLeft;

        // Tombol cepat Uji Oklusi di kanan bawah
        var btnGo = new GameObject("P3_OcclusionBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(canvasGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 70f);
        btnRt.sizeDelta = new Vector2(720f, 96f);
        btnGo.GetComponent<Image>().color = new Color(0.92f, 0.42f, 0.06f, 0.92f);

        var btnTxtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        btnTxtGo.transform.SetParent(btnGo.transform, false);
        var btnTxtRt = btnTxtGo.GetComponent<RectTransform>();
        btnTxtRt.anchorMin = Vector2.zero;
        btnTxtRt.anchorMax = Vector2.one;
        btnTxtRt.offsetMin = new Vector2(16f, 8f);
        btnTxtRt.offsetMax = new Vector2(-16f, -8f);
        _btnText = btnTxtGo.GetComponent<Text>();
        _btnText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        _btnText.fontSize = 28;
        _btnText.fontStyle = FontStyle.Bold;
        _btnText.color = Color.white;
        _btnText.alignment = TextAnchor.MiddleCenter;
        _btnText.text = "Uji DepthMask: Pindahkan Kubus ke Belakang Tiang";

        btnGo.GetComponent<Button>().onClick.AddListener(ToggleCubeOcclusionPosition);
    }

    private void ToggleCubeOcclusionPosition()
    {
        if (_tapToPlace == null) _tapToPlace = FindObjectOfType<TapToPlaceObject>();
        if (_tapToPlace == null) return;

        _isBehindPillar = !_isBehindPillar;
        if (_isBehindPillar)
        {
            GameObject pillar = GameObject.Find("Occlusion_Cylinder");
            Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
            Vector3 targetPos = new Vector3(0.22f, -0.50f, 1.95f);
            if (pillar != null && cam != null)
            {
                Vector3 camPos = cam.transform.position;
                Vector3 pPos = pillar.transform.position;
                Vector3 toPillar = new Vector3(pPos.x - camPos.x, 0f, pPos.z - camPos.z);
                float dist = Mathf.Max(0.5f, toPillar.magnitude);
                Vector3 dir = toPillar.normalized;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                float r = pillar.transform.localScale.x * 0.5f;
                float behindDist = dist + 0.45f;
                float edgeOffset = r * (behindDist / dist);
                targetPos = new Vector3(camPos.x, 0f, camPos.z) + dir * behindDist + right * edgeOffset;
                targetPos.y = -0.50f;
            }
            // Tepat di tepi kanan belakang Occlusion_Cylinder sehingga separuh kubus terpotong rapi!
            _tapToPlace.MoveToWorldPosition(targetPos);
            if (_btnText != null) _btnText.text = "Kembalikan Kubus ke Depan Lantai (Lihat Bayangan)";
        }
        else
        {
            _tapToPlace.MoveToWorldPosition(new Vector3(0.0f, -0.50f, 1.05f));
            if (_btnText != null) _btnText.text = "Uji DepthMask: Pindahkan Kubus ke Belakang Tiang";
        }
    }

    void OnEnable()
    {
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived += OnCameraFrameReceived;
        }
    }

    void OnDisable()
    {
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived -= OnCameraFrameReceived;
        }
    }

    void Update()
    {
        if (ARNonARCoreFallback.IsFallbackActive)
        {
            UpdateFallbackWebCamLightEstimation();
        }
        RefreshP3Hud();
    }

    private void UpdateFallbackWebCamLightEstimation()
    {
        _sampleTimer += Time.unscaledDeltaTime;
        if (_sampleTimer < 0.15f) return;
        _sampleTimer = 0f;

        WebCamTexture tex = ARNonARCoreFallback.ActiveWebCam;
        if (tex == null || !tex.isPlaying || tex.width <= 16) return;

        int w = tex.width;
        int h = tex.height;
        int total = w * h;
        if (_pixelBuffer == null || _pixelBuffer.Length != total)
        {
            _pixelBuffer = new Color32[total];
        }
        tex.GetPixels32(_pixelBuffer);

        int stepX = Mathf.Max(20, w / 16);
        int stepY = Mathf.Max(20, h / 10);
        double rSum = 0, gSum = 0, bSum = 0;
        int count = 0;

        for (int y = stepY / 2; y < h; y += stepY)
        {
            int row = y * w;
            for (int x = stepX / 2; x < w; x += stepX)
            {
                Color32 c = _pixelBuffer[row + x];
                rSum += c.r / 255.0;
                gSum += c.g / 255.0;
                bSum += c.b / 255.0;
                count++;
            }
        }

        if (count > 0)
        {
            float mr = (float)(rSum / count);
            float mg = (float)(gSum / count);
            float mb = (float)(bSum / count);
            _measuredBrightness = Mathf.Clamp01(0.299f * mr + 0.587f * mg + 0.114f * mb);

            float maxCh = Mathf.Max(0.05f, Mathf.Max(mr, Mathf.Max(mg, mb)));
            Color normTint = new Color(
                Mathf.Lerp(1f, mr / maxCh, 0.45f),
                Mathf.Lerp(1f, mg / maxCh, 0.45f),
                Mathf.Lerp(1f, mb / maxCh, 0.45f),
                1f
            );
            _measuredTint = Color.Lerp(_measuredTint, normTint, 0.35f);

            // Terapkan terang-gelap langsung ke Directional Light & Ambient Scene agar perubahan cahaya terlihat jelas
            float targetIntensity = Mathf.Lerp(0.10f, 1.45f, Mathf.Clamp01(_measuredBrightness * 1.35f));
            _directionalLight.intensity = Mathf.Lerp(_directionalLight.intensity, targetIntensity, 0.35f);
            _directionalLight.color = _measuredTint;
            RenderSettings.ambientLight = Color.Lerp(
                new Color(0.05f, 0.06f, 0.08f),
                new Color(0.45f, 0.48f, 0.52f) * _measuredTint,
                _measuredBrightness
            );
        }
    }

    private void RefreshP3Hud()
    {
        if (_hudText == null || _directionalLight == null) return;
        var inv = CultureInfo.InvariantCulture;
        string zone = _isBehindPillar ? "BELAKANG TIANG (Uji Terpotong DepthMask)" : "DEPAN LANTAI (Uji Bayangan & Cahaya)";
        _hudText.text =
            "=== P3: SHADOW, DEPTH MASK & LIGHT ===\n" +
            $"Mode : {ARNonARCoreFallback.FallbackModeLabel}\n" +
            $"Cahaya Kamera : {(_measuredBrightness * 100f).ToString("F0", inv)}% | Light Intensity : {_directionalLight.intensity.ToString("F2", inv)}\n" +
            $"Posisi Uji : {zone}\n" +
            "Tips: Cincin Oranye = Kaki Tiang Oklusi (Z=1.5m). Tutup/arahkan ke lampu untuk uji Light!";
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        if (args.lightEstimation.averageBrightness.HasValue)
        {
            _measuredBrightness = args.lightEstimation.averageBrightness.Value;
            _directionalLight.intensity = Mathf.Lerp(0.15f, 1.4f, _measuredBrightness);
        }

        if (args.lightEstimation.averageColorTemperature.HasValue)
        {
            _directionalLight.colorTemperature = args.lightEstimation.averageColorTemperature.Value;
            _directionalLight.useColorTemperature = true;
        }

        if (args.lightEstimation.colorCorrection.HasValue)
        {
            _directionalLight.color = args.lightEstimation.colorCorrection.Value;
        }
    }
}
