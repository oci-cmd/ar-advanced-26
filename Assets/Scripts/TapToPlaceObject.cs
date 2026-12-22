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

    [Tooltip("Angkat titik tengah kubus setengah tingginya agar menapak lantai & tidak menutupi bayangan")]
    public float surfaceHeightOffset = 0.05f;

    private ARRaycastManager _arRaycastManager;
    private GameObject _spawnedObject;
    private static List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    public bool HasSpawnedObject => _spawnedObject != null;

    void Awake()
    {
        // Mengambil referensi komponen ARRaycastManager pada XR Origin
        _arRaycastManager = GetComponent<ARRaycastManager>();
    }

    void Update()
    {
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
        {
            return;
        }

        if (touch.phase == TouchPhase.Began)
        {
            // 3A. Jalur ARCore SLAM (perangkat mendukung ARCore)
            if (!ARNonARCoreFallback.IsFallbackActive && _arRaycastManager != null && _arRaycastManager.enabled)
            {
                if (_arRaycastManager.Raycast(touch.position, _hits, TrackableType.PlaneWithinPolygon))
                {
                    Pose pose = _hits[0].pose;
                    PlaceOrMove(pose.position + Vector3.up * surfaceHeightOffset, pose.rotation);
                }
                return;
            }

            // 3B. Jalur Fallback Non-ARCore (realme C53 / perangkat tanpa ARCore)
            Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(touch.position);
                RaycastHit[] hits = Physics.RaycastAll(ray, 25f);
                RaycastHit? bestFloorHit = null;
                float bestDist = float.MaxValue;

                for (int i = 0; i < hits.Length; i++)
                {
                    // Abaikan Occlusion_Cylinder agar pengguna bisa mengetuk lantai di belakang tiang oklusi
                    if (hits[i].collider != null && hits[i].collider.gameObject.name == "Occlusion_Cylinder")
                        continue;

                    if (hits[i].distance < bestDist)
                    {
                        bestDist = hits[i].distance;
                        bestFloorHit = hits[i];
                    }
                }

                if (bestFloorHit.HasValue)
                {
                    Vector3 p = bestFloorHit.Value.point;
                    p.y += surfaceHeightOffset;
                    PlaceOrMove(p, Quaternion.identity);
                }
                else
                {
                    Vector3 fallbackPos = cam.transform.position + cam.transform.forward * 1.15f;
                    fallbackPos.y = -0.55f + surfaceHeightOffset;
                    PlaceOrMove(fallbackPos, Quaternion.identity);
                }
            }
        }
    }

    public void MoveToWorldPosition(Vector3 worldPos)
    {
        PlaceOrMove(worldPos, Quaternion.identity);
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
