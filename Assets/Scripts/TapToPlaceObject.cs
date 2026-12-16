// FILE: TapToPlaceObject.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Memastikan komponen ARRaycastManager terpasang otomatis di objek ini
[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlaceObject : MonoBehaviour
{
    [Header("Pengaturan Objek Virtual")]
    [Tooltip("Prefab objek 3D yang akan diletakkan di dunia nyata")]
    public GameObject objectToPlace;

    private ARRaycastManager _arRaycastManager;
    private GameObject _spawnedObject;
    private static List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    void Awake()
    {
        // Mengambil referensi komponen ARRaycastManager pada XR Origin
        _arRaycastManager = GetComponent<ARRaycastManager>();
    }

    void Update()
    {
        // 1. Memeriksa apakah ada sentuhan jari di layar smartphone
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        // 2. Hanya mengeksekusi aksi saat jari baru pertama kali menyentuh layar
        if (touch.phase == TouchPhase.Began)
        {
            // 3. Menembakkan sinar (Raycast) dari koordinat sentuhan layar ke bidang fisik
            // TrackableType.PlaneWithinPolygon memastikan tembakan mengenai bidang lantai yang sah
            if (_arRaycastManager.Raycast(touch.position, _hits, TrackableType.PlaneWithinPolygon))
            {
                // Mengambil pose (posisi X, Y, Z dan rotasi) dari titik benturan pertama di lantai
                Pose hitPose = _hits[0].pose;

                if (_spawnedObject == null)
                {
                    // Menampilkan objek baru jika sebelumnya belum ada objek yang dimunculkan
                    _spawnedObject = Instantiate(objectToPlace, hitPose.position, hitPose.rotation);
                    Debug.Log("Objek AR berhasil diletakkan pada posisi: " + hitPose.position);
                }
                else
                {
                    // Memindahkan posisi objek yang sudah ada ke lokasi sentuhan baru
                    _spawnedObject.transform.position = hitPose.position;
                    _spawnedObject.transform.rotation = hitPose.rotation;
                    Debug.Log("Posisi objek AR diperbarui ke: " + hitPose.position);
                }
            }
        }
    }
}
