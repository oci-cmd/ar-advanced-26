// FILE: Assets/Scripts/TapToPlaceObject.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Memastikan komponen ARRaycastManager terpasang otomatis di objek ini
[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlaceObject : MonoBehaviour
{
    [Header("Pengaturan Objek Virtual")]
    [Tooltip("Prefab objek 3D yang akan diletakkan di dunia nyata")]
    public GameObject objectToPlace;

    [Header("Visualisasi Sumbu Koordinat 6-DoF (Pertemuan 2)")]
    [Tooltip("Tampilkan sumbu X (Merah), Y (Hijau), Z (Biru) dan cincin dasar pada kubus kalibrasi")]
    public bool showSpatialAxes = false;

    private ARRaycastManager _arRaycastManager;
    private GameObject _spawnedObject;
    private static List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    void Awake()
    {
        // Mengambil referensi komponen ARRaycastManager pada XR Origin
        _arRaycastManager = GetComponent<ARRaycastManager>();

        // Aktifkan otomatis sumbu koordinat 6-DoF jika scene memiliki ARPipelineMonitor (Pertemuan 2)
        if (!showSpatialAxes && FindObjectOfType<ARPipelineMonitor>() != null)
        {
            showSpatialAxes = true;
        }
    }

    void Update()
    {
        // 1. Memeriksa apakah ada sentuhan jari di layar smartphone
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
        {
            return;
        }

        // 2. Hanya mengeksekusi aksi saat jari baru pertama kali menyentuh layar
        if (touch.phase == TouchPhase.Began)
        {
            // 3A. Jalur ARCore SLAM (perangkat mendukung ARCore)
            if (!ARNonARCoreFallback.IsFallbackActive && _arRaycastManager != null && _arRaycastManager.enabled)
            {
                if (_arRaycastManager.Raycast(touch.position, _hits, TrackableType.PlaneWithinPolygon))
                {
                    PlaceOrMove(_hits[0].pose.position, _hits[0].pose.rotation);
                }
                return;
            }

            // 3B. Jalur Fallback Non-ARCore (realme C53 / perangkat tanpa ARCore)
            Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(touch.position);
                if (Physics.Raycast(ray, out RaycastHit hit, 25f))
                {
                    PlaceOrMove(hit.point, Quaternion.identity);
                }
                else
                {
                    Vector3 fallbackPos = cam.transform.position + cam.transform.forward * 1.2f;
                    fallbackPos.y = -0.55f;
                    PlaceOrMove(fallbackPos, Quaternion.identity);
                }
            }
        }
    }

    private void PlaceOrMove(Vector3 pos, Quaternion rot)
    {
        if (_spawnedObject == null)
        {
            _spawnedObject = Instantiate(objectToPlace, pos, rot);
            if (showSpatialAxes)
            {
                AttachSpatialAxisGizmo(_spawnedObject);
            }
            Debug.Log("Objek AR berhasil diletakkan pada posisi: " + pos);
        }
        else
        {
            _spawnedObject.transform.position = pos;
            _spawnedObject.transform.rotation = rot;
            Debug.Log("Posisi objek AR diperbarui ke: " + pos);
        }
    }

    /// <summary>
    /// Menambahkan visualisasi 3 sumbu koordinat 6-DoF (X=Merah, Y=Hijau, Z=Biru) di sekitar objek kalibrasi
    /// agar mahasiswa dapat membedakan orientasi spasial pada Pertemuan 2.
    /// </summary>
    private void AttachSpatialAxisGizmo(GameObject target)
    {
        if (target == null || target.transform.Find("P2_SpatialGizmo") != null) return;

        var gizmoRoot = new GameObject("P2_SpatialGizmo");
        gizmoRoot.transform.SetParent(target.transform, false);
        // Kompensasi skala objek (misal AR_Cube skala 0.1 -> gizmo tetap ukuran ruang nyata)
        Vector3 s = target.transform.localScale;
        gizmoRoot.transform.localScale = new Vector3(
            s.x > 0.001f ? 1f / s.x : 1f,
            s.y > 0.001f ? 1f / s.y : 1f,
            s.z > 0.001f ? 1f / s.z : 1f
        );

        CreateAxisBar(gizmoRoot.transform, "Axis_X_Red", new Vector3(0.09f, 0f, 0f), new Vector3(0.18f, 0.01f, 0.01f), new Color(0.95f, 0.22f, 0.22f));
        CreateAxisBar(gizmoRoot.transform, "Axis_Y_Green", new Vector3(0f, 0.09f, 0f), new Vector3(0.01f, 0.18f, 0.01f), new Color(0.20f, 0.90f, 0.35f));
        CreateAxisBar(gizmoRoot.transform, "Axis_Z_Blue", new Vector3(0f, 0f, 0.09f), new Vector3(0.01f, 0.01f, 0.18f), new Color(0.18f, 0.55f, 1.0f));
        CreateAxisBar(gizmoRoot.transform, "Base_CalibPad", new Vector3(0f, -0.052f, 0f), new Vector3(0.16f, 0.004f, 0.16f), new Color(1.0f, 0.84f, 0.15f));
    }

    private void CreateAxisBar(Transform parent, string name, Vector3 localPos, Vector3 localScale, Color color)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = name;
        bar.transform.SetParent(parent, false);
        bar.transform.localPosition = localPos;
        bar.transform.localScale = localScale;

        Collider col = bar.GetComponent<Collider>();
        if (col != null) Destroy(col);

        var mr = bar.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Shader sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Standard");
            var mat = new Material(sh);
            mat.color = color;
            mr.sharedMaterial = mat;
        }
    }
}
