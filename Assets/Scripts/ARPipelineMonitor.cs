// FILE: ARPipelineMonitor.cs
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

    private ARSession _arSession;
    private ARPlaneManager _planeManager;
    private float _deltaTime = 0.0f;
    private StringBuilder _infoBuilder = new StringBuilder();

    void Awake()
    {
        // 1. Mengambil referensi komponen ARSession dan ARPlaneManager
        _arSession = FindObjectOfType<ARSession>();
        _planeManager = FindObjectOfType<ARPlaneManager>();

        if (arCamera == null)
        {
            arCamera = Camera.main;
        }
    }

    void Update()
    {
        // 2. Menghitung Kecepatan Frame Per Detik (FPS / Frame Pacing)
        _deltaTime += (Time.unscaledDeltaTime - _deltaTime) * 0.1f;
        float fps = _deltaTime > 0.0001f ? 1.0f / _deltaTime : 0.0f;

        // 3. Mengambil Status Tracking Sensor dari ARSession (atau Fallback Non-ARCore)
        bool isFallback = ARNonARCoreFallback.IsFallbackActive;
        string trackingState = isFallback
            ? $"FallbackActive ({ARNonARCoreFallback.FallbackModeLabel})"
            : ARSession.state.ToString();
        string notTrackingReason = isFallback
            ? "Unsupported (Non-ARCore Fallback)"
            : ARSession.notTrackingReason.ToString();

        // 4. Mengambil Koordinat Posisi 6-DoF Kamera (VIO Odometry / Sensor Fallback)
        Vector3 camPos = arCamera != null ? arCamera.transform.position : Vector3.zero;
        Vector3 camRot = arCamera != null ? arCamera.transform.eulerAngles : Vector3.zero;

        // 5. Menghitung Jumlah Bidang Fisik yang Berhasil Dipetakan
        int planeCount = isFallback
            ? ARNonARCoreFallback.FallbackPlaneCount
            : (_planeManager != null ? _planeManager.trackables.count : 0);

        // 6. Menyusun Informasi Diagnostik ke Tampilan Layar
        _infoBuilder.Clear();
        _infoBuilder.AppendLine("=== AR PIPELINE MONITOR (P2) ===");
        _infoBuilder.AppendLine($"Mode             : {ARNonARCoreFallback.FallbackModeLabel}");
        _infoBuilder.AppendLine($"Frame Rate (FPS) : {fps:F1} FPS");
        _infoBuilder.AppendLine($"Tracking State   : {trackingState}");
        _infoBuilder.AppendLine($"Failure Reason   : {notTrackingReason}");
        _infoBuilder.AppendLine("--------------------------------");
        _infoBuilder.AppendLine($"Posisi X, Y, Z   : ({camPos.x:F2}, {camPos.y:F2}, {camPos.z:F2}) meter");
        _infoBuilder.AppendLine($"Rotasi (P/Y/R)   : ({camRot.x:F1}\u00b0, {camRot.y:F1}\u00b0, {camRot.z:F1}\u00b0)");
        _infoBuilder.AppendLine($"Bidang Terdeteksi: {planeCount} bidang");

        if (fps < 30.0f)
        {
            _infoBuilder.AppendLine("[PERINGATAN]: FPS Rendah! Beban GPU tinggi.");
        }
        if (isFallback)
        {
            _infoBuilder.AppendLine("[INFO]: Kamera live & sensor fallback aktif.");
        }
        else if (notTrackingReason == "InsufficientFeatures")
        {
            _infoBuilder.AppendLine("[MITIGASI]: Arahkan kamera ke area bertekstur!");
        }
        else if (notTrackingReason == "ExcessiveMotion")
        {
            _infoBuilder.AppendLine("[MITIGASI]: Gerakan terlalu cepat, perlambat!");
        }

        if (diagnosticText != null)
        {
            diagnosticText.text = _infoBuilder.ToString();
        }
    }
}
