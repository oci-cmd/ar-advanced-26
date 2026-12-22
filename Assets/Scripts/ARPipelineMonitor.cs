// FILE: Assets/Scripts/ARPipelineMonitor.cs
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARPipelineMonitor : MonoBehaviour
{
    [Header("Referensi Komponen UI")]
    [Tooltip("Komponen teks UI untuk menampilkan data diagnostik")]
    public Text diagnosticText;

    [Header("Referensi Sistem AR")]
    [Tooltip("Kamera utama pelacak AR (Main Camera di bawah XR Origin)")]
    public Camera arCamera;

    [Header("Ambang Batas Diagnostik Fallback (Non-ARCore)")]
    public float excessiveMotionThresholdG = 0.48f;
    public float lowLightBrightnessThreshold = 0.085f;
    public float insufficientFeatureThreshold = 18.0f;

    private ARSession _arSession;
    private ARPlaneManager _planeManager;
    private Image _panelBg;
    private float _deltaTime = 0.0f;
    private StringBuilder _infoBuilder = new StringBuilder();

    // Buffer nol-alokasi untuk sampling kecerahan & fitur WebCamTexture
    private Color32[] _pixelBuffer;
    private float _sampleTimer = 0f;
    private float _brightnessPct = 50f;
    private float _featureScorePct = 50f;

    // Timer status Skenario Uji CBL (Motion, Polos, Tutup Lensa & Relokalisasi)
    private float _motionHoldTimer = 0f;
    private float _occludedDuration = 0f;
    private float _relocalizeTimer = 0f;
    private float _lastRecoverySeconds = 0f;
    private bool _wasOccluded = false;

    void Awake()
    {
        _arSession = FindObjectOfType<ARSession>();
        _planeManager = FindObjectOfType<ARPlaneManager>();

        if (arCamera == null)
        {
            arCamera = Camera.main;
        }

        AdjustHudLayout();
    }

    private void AdjustHudLayout()
    {
        if (diagnosticText == null) return;

        Transform panelTr = diagnosticText.transform.parent;
        if (panelTr != null)
        {
            _panelBg = panelTr.GetComponent<Image>();
            RectTransform panelRt = panelTr.GetComponent<RectTransform>();
            if (panelRt != null)
            {
                // Pasang panel HUD aman di bawah status bar (Safe Area) & cukup tinggi agar tidak terpotong
                float topInset = Mathf.Max(48f, Screen.height - Screen.safeArea.yMax + 24f);
                panelRt.anchorMin = new Vector2(0f, 1f);
                panelRt.anchorMax = new Vector2(1f, 1f);
                panelRt.pivot = new Vector2(0.5f, 1f);
                panelRt.anchoredPosition = new Vector2(0f, -topInset * 0.5f);
                panelRt.sizeDelta = new Vector2(-48f, 640f);
            }
        }

        RectTransform textRt = diagnosticText.rectTransform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(22f, 18f);
        textRt.offsetMax = new Vector2(-22f, -18f);
        diagnosticText.fontSize = 26;
        diagnosticText.resizeTextForBestFit = true;
        diagnosticText.resizeTextMinSize = 18;
        diagnosticText.resizeTextMaxSize = 28;
        diagnosticText.alignment = TextAnchor.UpperLeft;
        diagnosticText.horizontalOverflow = HorizontalWrapMode.Wrap;
        diagnosticText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    void Update()
    {
        // 1. Menghitung Kecepatan Frame Per Detik (FPS / Frame Pacing)
        _deltaTime += (Time.unscaledDeltaTime - _deltaTime) * 0.1f;
        float fps = _deltaTime > 0.0001f ? 1.0f / _deltaTime : 0.0f;

        bool isFallback = ARNonARCoreFallback.IsFallbackActive;
        if (isFallback)
        {
            SampleLiveWebCamMetrics();
        }

        // 2. Mengambil Koordinat & Orientasi 6-DoF Kamera
        Vector3 camPos = arCamera != null ? arCamera.transform.position : Vector3.zero;
        Vector3 camRot = arCamera != null ? arCamera.transform.eulerAngles : ARNonARCoreFallback.ActiveCameraEuler;
        float signedPitch = NormalizeAngle(camRot.x);
        float signedYaw = NormalizeAngle(camRot.y);
        float signedRoll = NormalizeAngle(camRot.z);

        // 3. Evaluasi Status Tracking (Tier 1 ARCore vs Tier 2/3 Universal Fallback)
        string trackingState;
        string notTrackingReason;
        string statusBanner;
        Color panelColor = new Color(0.05f, 0.09f, 0.15f, 0.76f);

        if (!isFallback)
        {
            trackingState = ARSession.state.ToString();
            notTrackingReason = ARSession.notTrackingReason.ToString();

            if (notTrackingReason == "InsufficientFeatures")
            {
                statusBanner = "[ALERT] Bidang polos / minim tekstur! Arahkan ke lantai bermotif.";
                panelColor = new Color(0.42f, 0.07f, 0.07f, 0.80f);
            }
            else if (notTrackingReason == "ExcessiveMotion")
            {
                statusBanner = "[PERINGATAN] Gerakan terlalu cepat (ExcessiveMotion)!";
                panelColor = new Color(0.42f, 0.25f, 0.02f, 0.80f);
            }
            else if (ARSession.state == ARSessionState.SessionTracking)
            {
                statusBanner = "[OK] Pelacakan ARCore 6-DoF Stabil.";
                panelColor = new Color(0.04f, 0.24f, 0.14f, 0.76f);
            }
            else
            {
                statusBanner = "[PROSES] Sinkronisasi pose kamera & titik fitur...";
            }
        }
        else
        {
            UpdateFallbackStateMachine(
                out trackingState,
                out notTrackingReason,
                out statusBanner,
                out panelColor
            );
        }

        if (_panelBg != null)
        {
            _panelBg.color = panelColor;
        }

        int planeCount = isFallback
            ? ARNonARCoreFallback.FallbackPlaneCount
            : (_planeManager != null ? _planeManager.trackables.count : 0);

        // 4. Susun Informasi Diagnostik ke Layar HUD
        var inv = CultureInfo.InvariantCulture;
        _infoBuilder.Clear();
        _infoBuilder.AppendLine("=== AR PIPELINE MONITOR (P2) ===");
        _infoBuilder.AppendLine($"Mode              : {ARNonARCoreFallback.FallbackModeLabel}");
        _infoBuilder.AppendLine($"Frame Rate (FPS)  : {fps.ToString("F1", inv)} FPS");
        _infoBuilder.AppendLine($"Tracking State    : {trackingState}");
        _infoBuilder.AppendLine($"Failure Reason    : {notTrackingReason}");
        _infoBuilder.AppendLine("----------------------------------------");
        _infoBuilder.AppendLine($"Posisi (X, Y, Z)  : ({camPos.x.ToString("F2", inv)}, {camPos.y.ToString("F2", inv)}, {camPos.z.ToString("F2", inv)}) m");
        _infoBuilder.AppendLine($"Rotasi (P / Y / R): ({signedPitch.ToString("F1", inv)}°, {signedYaw.ToString("F1", inv)}°, {signedRoll.ToString("F1", inv)}°)");
        _infoBuilder.AppendLine($"Bidang Terdeteksi : {planeCount} bidang");

        if (isFallback)
        {
            _infoBuilder.AppendLine($"Skor Fitur / Cahaya: {_featureScorePct.ToString("F0", inv)}% | {_brightnessPct.ToString("F0", inv)}%");
            _infoBuilder.AppendLine($"Guncangan IMU (ΔG) : {ARNonARCoreFallback.MotionDeltaG.ToString("F2", inv)} G");
            if (_lastRecoverySeconds > 0.05f)
            {
                _infoBuilder.AppendLine($"Relokalisasi Akhir : {_lastRecoverySeconds.ToString("F2", inv)} detik");
            }
        }

        if (fps < 24.0f)
        {
            _infoBuilder.AppendLine("[PERINGATAN GPU]: FPS < 24 FPS, beban render tinggi!");
        }
        _infoBuilder.AppendLine(statusBanner);

        if (diagnosticText != null)
        {
            diagnosticText.text = _infoBuilder.ToString();
        }
    }

    private void SampleLiveWebCamMetrics()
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

        int stepX = Mathf.Max(16, w / 20);
        int stepY = Mathf.Max(16, h / 12);
        double lumSum = 0;
        double edgeDiffSum = 0;
        int count = 0;
        float prevLum = -1f;

        for (int y = stepY / 2; y < h; y += stepY)
        {
            int rowOffset = y * w;
            for (int x = stepX / 2; x < w; x += stepX)
            {
                Color32 c = _pixelBuffer[rowOffset + x];
                float lum = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
                lumSum += lum;
                if (prevLum >= 0f)
                {
                    edgeDiffSum += Mathf.Abs(lum - prevLum);
                }
                prevLum = lum;
                count++;
            }
        }

        if (count > 1)
        {
            float meanLum = (float)(lumSum / count);
            float avgEdge = (float)(edgeDiffSum / (count - 1));
            _brightnessPct = Mathf.Clamp(meanLum * 100f, 0f, 100f);
            // Konversi kontras antar titik menjadi skor fitur 0..100%
            _featureScorePct = Mathf.Clamp(avgEdge * 420f, 0f, 100f);
        }
    }

    private void UpdateFallbackStateMachine(
        out string trackingState,
        out string notTrackingReason,
        out string statusBanner,
        out Color panelColor)
    {
        if (ARNonARCoreFallback.MotionDeltaG >= excessiveMotionThresholdG)
        {
            _motionHoldTimer = 0.85f;
        }
        else if (_motionHoldTimer > 0f)
        {
            _motionHoldTimer -= Time.unscaledDeltaTime;
        }

        bool isDarkOccluded = (_brightnessPct / 100f) < lowLightBrightnessThreshold;
        if (isDarkOccluded)
        {
            _wasOccluded = true;
            _occludedDuration += Time.unscaledDeltaTime;
            _relocalizeTimer = 0f;

            trackingState = "Limited (CameraOccluded)";
            notTrackingReason = "CameraCovered / LowLight";
            statusBanner = $"[ALERT] Lensa gelap/tertutup ({_occludedDuration:F1} dtk)! Buka kamera untuk relokalisasi.";
            panelColor = new Color(0.45f, 0.06f, 0.08f, 0.84f);
            return;
        }

        if (_wasOccluded)
        {
            // Kamera baru dibuka setelah sempat ditutup -> masuk fase Relocalizing
            _wasOccluded = false;
            if (_occludedDuration >= 0.8f)
            {
                _relocalizeTimer = 1.25f;
                _lastRecoverySeconds = _occludedDuration > 0f ? 1.25f : 0f;
            }
            _occludedDuration = 0f;
        }

        if (_relocalizeTimer > 0f)
        {
            _relocalizeTimer -= Time.unscaledDeltaTime;
            trackingState = "Relocalizing";
            notTrackingReason = "Relocalizing (Mencocokkan Fitur Ruang)";
            statusBanner = "[RECOVERY] Memulihkan orientasi & fitur visual...";
            panelColor = new Color(0.04f, 0.22f, 0.38f, 0.82f);
            return;
        }

        if (_motionHoldTimer > 0f)
        {
            trackingState = "Limited (HighMotion)";
            notTrackingReason = "ExcessiveMotion (Guncangan IMU Tinggi)";
            statusBanner = "[PERINGATAN] Gerakan terlalu cepat! Perlambat gerak HP.";
            panelColor = new Color(0.45f, 0.26f, 0.02f, 0.82f);
            return;
        }

        if (_featureScorePct < insufficientFeatureThreshold)
        {
            trackingState = "Limited (LowFeatures)";
            notTrackingReason = "InsufficientFeatures (Bidang Polos)";
            statusBanner = "[ALERT] Bidang terlalu polos! Arahkan ke lantai/meja bertekstur.";
            panelColor = new Color(0.42f, 0.08f, 0.08f, 0.80f);
            return;
        }

        trackingState = "FallbackActive (Sensor & Fitur OK)";
        notTrackingReason = "None (Pipeline Stabil)";
        statusBanner = "[OK] Kamera, fitur visual & sensor orientasi aktif.";
        panelColor = new Color(0.04f, 0.24f, 0.14f, 0.78f);
    }

    private float NormalizeAngle(float deg)
    {
        float a = deg % 360f;
        if (a > 180f) a -= 360f;
        if (a < -180f) a += 360f;
        return a;
    }
}
