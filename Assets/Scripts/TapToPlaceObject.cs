// FILE: TapToPlaceObject.cs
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
            Debug.Log("Objek AR berhasil diletakkan pada posisi: " + pos);
        }
        else
        {
            _spawnedObject.transform.position = pos;
            _spawnedObject.transform.rotation = rot;
            Debug.Log("Posisi objek AR diperbarui ke: " + pos);
        }
    }
}
