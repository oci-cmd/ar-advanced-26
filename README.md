# Augmented Reality Advanced (`RKK-0601`) — STMIK IKMI Cirebon

Repositori resmi bahan ajar dan referensi latihan mandiri mata kuliah **Augmented Reality Advanced (`RKK-0601`)** — Program Studi S1 Rekayasa Perangkat Lunak, **STMIK IKMI Cirebon** (Semester Genap TA 2026/2027).  
**Dosen Pengampu:** Rosidin, S.Kom., M.Kom.

> **Petunjuk Penting untuk Mahasiswa:**
> 1. Gunakan repositori ini sebagai **referensi belajar dan latihan mandiri**. Untuk file lengkap panduan langkah demi langkah latihan sendiri dari awal hingga uji HP, baca **[`PANDUAN_PRAKTIKUM_MANDIRI.md`](./PANDUAN_PRAKTIKUM_MANDIRI.md)**.
> 2. Saat **mengumpulkan tugas**, tetap unggah ke **repositori GitHub pribadi Anda masing-masing** (jangan lupa `.gitignore` agar `Library/`, `Temp/`, `Builds/`, dan `*.apk` tidak ikut ter-push).
> 3. **Keterbatasan Perangkat Laptop (Tugas 2: P4–P7)?** Apabila RAM/SSD laptop tidak memadai untuk memasang Unity + Android Build Support (`~15 GB`), Anda dapat mengikuti **Jalur A: PlayCanvas WebAR (`https://playcanvas.com/`)** yang berjalan 100% di browser dengan output dan metrik yang telah diselaraskan persis dengan proyek Unity 3D di repositori ini.

---

## 1. Peta 4 Branch pada Repositori Ini

Repositori ini dibagi menjadi **4 branch terpisah** sesuai tahapan praktikum (klik tautan branch atau gunakan `git checkout`):

| Branch | Pertemuan & Topik | Scene Utama | File Inti (Skrip / Shader) | Tautan Langsung |
| :--- | :--- | :--- | :--- | :--- |
| **`praktikum-1`** | **P1 — AR Basics & All-Smartphone Fallback** | `Assets/Scenes/P1_ARBasicsScene.unity` | `TapToPlaceObject.cs`, `ARNonARCoreFallback.cs` | [`tree/praktikum-1`](https://github.com/oci-cmd/ar-advanced-26/tree/praktikum-1) |
| **`praktikum-2`** | **P2 — AR Pipeline Monitor & 3-Axis Probe** | `Assets/Scenes/P2_TrackingDiagnosticsScene.unity` | `ARPipelineMonitor.cs`, `ARNonARCoreFallback.cs`, `TapToPlaceObject.cs` | [`tree/praktikum-2`](https://github.com/oci-cmd/ar-advanced-26/tree/praktikum-2) |
| **`praktikum-3`** | **P3 — Shader AR (Shadow, DepthMask, Light)** | `Assets/Scenes/P3_ShaderRenderingScene.unity` | `ARShadowReceiver.shader`, `DepthMask.shader`, `ARLightEstimator.cs`, `ARNonARCoreFallback.cs`, `TapToPlaceObject.cs` | [`tree/praktikum-3`](https://github.com/oci-cmd/ar-advanced-26/tree/praktikum-3) |
| **`tugas-2-p4-p7`** | **Tugas 2 (P4–P7) — Cloud, IoT, CV, & UX** | `Assets/Scenes/Tugas2_P4P7_Scene.unity` | `ARTugas2UnityManager.cs`, `cloud_status.json`, `ARNonARCoreFallback.cs` | [`tree/tugas-2-p4-p7`](https://github.com/oci-cmd/ar-advanced-26/tree/tugas-2-p4-p7) |

---

## 2. Spesifikasi Lingkungan & Standar Kompatibilitas *All Smartphone*

| Komponen | Konfigurasi Terverifikasi |
| :--- | :--- |
| **Unity Editor** | `2021.3.45f2 LTS` (*3D Core / Built-in Render Pipeline*) + **Android Build Support** (OpenJDK, Android SDK & NDK) |
| **Unity Package** | `AR Foundation 5.1.6`, `Google ARCore XR Plugin 5.1.6`, `XR Plug-in Management 4.5.2` |
| **Target OS & Arsitektur** | **Android 7.0 'Nougat' (API Level 24+)**, **IL2CPP**, centang **`ARMv7` & `ARM64`**, **OpenGLES3** (*hapus Vulkan*) |
| **Active Input Handling** | **Both** (*mendukung Input System XR `TrackedPoseDriver` & Input Manager lama*) |
| **Dukungan HP Non-ARCore** | `ARCore Requirement = Optional`, `ARSession.attemptUpdate = false`, + **`ARNonARCoreFallback.cs`** (*3-Tier: ARCore SLAM → Gyroscope+WebCam → AccelTilt+Touch+WebCam*) |
| **QualitySettings Bayangan (P3)** | Android **Medium**: `Hard and Soft Shadows`, `High Shadow Resolution`, `Two Cascades`, `Shadow Distance = 12` |

---

## 3. Cara Clone & Membuka Proyek per Branch

```bash
# Clone repositori lengkap lalu pilih branch yang ingin dipelajari:
git clone https://github.com/oci-cmd/ar-advanced-26.git
cd ar-advanced-26

# Pindah ke branch praktikum yang diinginkan:
git checkout praktikum-1      # Pertemuan 1
git checkout praktikum-2      # Pertemuan 2
git checkout praktikum-3      # Pertemuan 3
git checkout tugas-2-p4-p7  # Tugas 2 (Pertemuan 4 - 7)
```

Setelah berpindah branch:
1. Buka **Unity Hub** → **Add → Add project from disk** → pilih folder `ar-advanced-26` (gunakan **Unity `2021.3.45f2 LTS`**).
2. Saat pertama kali dibuka, Unity otomatis membangun ulang folder `Library/` (`~2–4 menit`).
3. Buka scene utama pada `Assets/Scenes/` sesuai branch yang aktif.
4. Untuk panduan latihan bertahap dari nol dan checklist uji coba di smartphone, lanjutkan membaca **[`PANDUAN_PRAKTIKUM_MANDIRI.md`](./PANDUAN_PRAKTIKUM_MANDIRI.md)**.

---

## 4. Kesetaraan Output Jalur Unity 3D vs Jalur Alternatif PlayCanvas (P4–P7)

Mahasiswa yang memakai **PlayCanvas (`https://playcanvas.com/`)** karena keterbatasan laptop tetap menghasilkan output yang setara dengan `ARTugas2UnityManager.cs` pada branch `tugas-2-p4-p7`:
- **Skala Kubus**: Terkunci `1:1` = **`0.25 m`** | Mode Bebas = **`0.36 m`** | Jarak reset = **`1.2 m`**
- **Ambang IoT & Warna**: `AMAN` Hijau (**`26.5 °C, 58%`**) → `SIAGA` Oranye (**`33.8 °C, 67%`**) → `DARURAT` Merah (**`41.2 °C, 74%`**)
- **Intensitas Cahaya (P6)**: `TERANG` = **`1.30`** | `REDUP` = **`0.35`** (+ reset `FPS Min`)
- **Cloud Endpoint (`cloud_status.json`)**: 8 field standar (`device_id`, `mahasiswa_nama`, `mahasiswa_nim`, `status_alarm`, `pesan`, `suhu`, `kelembapan`, `model_scale`).
