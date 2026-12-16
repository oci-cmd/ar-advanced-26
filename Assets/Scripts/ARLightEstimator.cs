// FILE: ARLightEstimator.cs
using UnityEngine;
using UnityEngine.XR.ARFoundation;

// Memastikan skrip terpasang pada objek yang memiliki Directional Light
[RequireComponent(typeof(Light))]
public class ARLightEstimator : MonoBehaviour
{
    [Header("Referensi AR Camera Manager")]
    [Tooltip("Tarik Main Camera AR di bawah XR Origin ke kolom ini")]
    public ARCameraManager arCameraManager;

    private Light _directionalLight;

    void Awake()
    {
        _directionalLight = GetComponent<Light>();
    }

    void OnEnable()
    {
        if (arCameraManager != null)
        {
            // Mendaftarkan event listener saat bingkai kamera baru diterima
            arCameraManager.frameReceived += OnCameraFrameReceived;
        }
    }

    void OnDisable()
    {
        if (arCameraManager != null)
        {
            // Melepaskan event listener saat objek dinonaktifkan
            arCameraManager.frameReceived -= OnCameraFrameReceived;
        }
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        // 1. Menyesuaikan Intensitas Terang Gelap Lampu (Ambient Brightness)
        if (args.lightEstimation.averageBrightness.HasValue)
        {
            _directionalLight.intensity = args.lightEstimation.averageBrightness.Value;
        }

        // 2. Menyesuaikan Suhu Warna Lampu (Color Temperature dalam Kelvin)
        if (args.lightEstimation.averageColorTemperature.HasValue)
        {
            _directionalLight.colorTemperature = args.lightEstimation.averageColorTemperature.Value;
            _directionalLight.useColorTemperature = true;
        }

        // 3. Menyesuaikan Warna Cahaya Lingkungan (Color Correction)
        if (args.lightEstimation.colorCorrection.HasValue)
        {
            _directionalLight.color = args.lightEstimation.colorCorrection.Value;
        }
    }
}
