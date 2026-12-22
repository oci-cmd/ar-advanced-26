# Augmented Reality Advanced (`RKK-0601`) — Unity AR Foundation Project

Repositori proyek praktikum **Mata Kuliah Augmented Reality Advanced** — Program Studi S1 Rekayasa Perangkat Lunak, **STMIK IKMI Cirebon** (TA 2026/2027).  
**Dosen Pengampu:** Rosidin, S.Kom., M.Kom.

Branch aktif (`tugas-2-p4-p7`) berisi implementasi lengkap **Tugas 2 Terpadu (Pertemuan 4 – 7)** yang dibangun di atas pondasi **Praktikum 1 – 3** dalam satu proyek Unity terpadu yang ringan dan hemat penyimpanan SSD.

---

## 1. Spesifikasi Lingkungan & Paket Unity

| Komponen | Versi / Konfigurasi Terverifikasi |
| :--- | :--- |
| **Unity Editor** | `2021.3.45f2 LTS` (*3D Built-in Render Pipeline*) |
| **AR Foundation** | `com.unity.xr.arfoundation` (`5.1.6`) |
| **Google ARCore XR Plugin** | `com.unity.xr.arcore` (`5.1.6`) |
| **XR Plug-in Management** | `com.unity.xr.management` (`4.5.2`) — Loader: **Google ARCore** (`InitManagerOnStart = true`) |
| **Graphics API (Android)** | **OpenGLES3** saja *(Vulkan dihapus)* |
| **Minimum API Level** | **Android 7.0 'Nougat' (API Level 24)** *(Universal v2)* |
| **Scripting Backend & ABI** | **IL2CPP** + **`ARMv7` (32-bit) & `ARM64` (64-bit)** |
| **ARCore Requirement** | **`Optional`** + `ARSession.attemptUpdate = false` *(dukungan HP Non-ARCore seperti realme C53)* |
| **Fallback Non-ARCore** | `ARNonARCoreFallback.cs` (*3-Tier: ARCore SLAM → Gyroscope + WebCam → Accel/Touch + WebCam*) |
| **Active Input Handling** | **Both** *(Old Input Manager + New Input System)* |
| **Internet Access** | **Require** (`forceInternetPermission = true` untuk `UnityWebRequest` Cloud JSON) |

---

## 2. Peta 4 Branch pada Repositori Ini

| Branch | Cakupan Modul | Scene Utama | Skrip / Shader Inti |
| :--- | :--- | :--- | :--- |
| **`praktikum-1`** | P1 — AR Basics, SLAM Plane & 6-DoF | `Assets/Scenes/P1_ARBasicsScene.unity` | `TapToPlaceObject.cs` |
| **`praktikum-2`** | P2 — AR Pipeline & HUD Diagnostik | `Assets/Scenes/P2_TrackingDiagnosticsScene.unity` | `ARPipelineMonitor.cs` |
| **`praktikum-3`** | P3 — Rekayasa Shader AR & Oklusi | `Assets/Scenes/P3_ShaderRenderingScene.unity` | `ARShadowReceiver.shader`, `DepthMask.shader`, `ARLightEstimator.cs` |
| **`tugas-2-p4-p7`** | **Tugas 2 (P4–P7)** — Cloud, IoT, Light/FPS, UX | `Assets/Scenes/Tugas2_P4P7_Scene.unity` | `ARTugas2UnityManager.cs`, `cloud_status.json` |

---

## 3. Cara Clone & Membuka Proyek di Unity Hub

```bash
# Clone repositori dan langsung masuk ke branch tugas-2-p4-p7
git clone -b tugas-2-p4-p7 https://github.com/oci-cmd/ar-advanced-26.git
cd ar-advanced-26

# Jika ingin berpindah ke branch praktikum lainnya:
git checkout praktikum-1
git checkout praktikum-2
git checkout praktikum-3
```

1. Buka **Unity Hub** → klik **Add → Add project from disk** → pilih folder `ar-advanced-26`.
2. Pastikan menggunakan **Unity `2021.3.45f2` LTS** (dengan modul **Android Build Support**: OpenJDK, Android SDK & NDK Tools).
3. Saat pertama kali dibuka, Unity akan me-rebuild folder `Library/` secara otomatis (~2–4 menit).
4. Buka scene **`Assets/Scenes/Tugas2_P4P7_Scene.unity`**.

---

## 4. Panduan Pembuatan Ulang Manual di Unity Editor (Tugas 2: P4 – P7)

Jika ingin merakit scene `Tugas2_P4P7_Scene` dari awal (duplikasi dari scene P3), ikuti langkah berikut agar tidak terjadi error atau konflik komponen:

### Langkah 1 — Siapkan Proyek & Pengaturan Wajib
1. Buka proyek P1–P3 di Unity `2021.3.45f2` (template *3D Core / Built-in RP*).
2. Pastikan paket `AR Foundation (5.1.6)`, `Google ARCore XR Plugin (5.1.6)`, dan `TextMeshPro` terpasang; pastikan **TMP Essential Resources** sudah diimpor (**Window → TextMeshPro → Import TMP Essential Resources**) agar `TMP_Text` tidak blank saat di-build ke APK.
3. Di **Edit → Project Settings → XR Plug-in Management** (tab Android), pastikan **Google ARCore** tercentang.
4. Di **Edit → Project Settings → Player** (tab Android):
   - **Graphics APIs**: Hapus `Vulkan`, sisakan **`OpenGLES3`**.
   - **Minimum API Level**: `Android 8.0 'Oreo' (API 26)`.
   - **Scripting Backend**: `IL2CPP`, centang **ARM64**.
   - **Active Input Handling**: Pilih **`Both`** *(wajib agar `TrackedPoseDriver` New Input System & `Input.GetTouch` Old Input sama-sama berjalan)*.
   - **Internet Access**: `Require`.
   - **Package Name**: Bedakan per aplikasi (misal `com.ikmi.arlanjut.tugas2`) jika ingin meng-install APK Tugas 2 berdampingan dengan APK P1–P3 di satu HP.

### Langkah 2 — Duplikasi & Bersihkan Konflik Scene P3
1. Di `Assets/Scenes/`, duplikasi `P3_ShaderRenderingScene.unity` menjadi **`Tugas2_P4P7_Scene.unity`**, lalu buka scene tersebut.
2. **Hapus objek `Occlusion_Cylinder`** (khusus P3) serta lepas komponen **`TapToPlaceObject`** dan **`ARRaycastManager`** dari `XR Origin` agar ketukan tombol UI tidak men-spawn kubus tambahan.
3. **Penting — Lepas `ARLightEstimator` dari `Directional Light`**: Di scene P3, `ARLightEstimator` menimpa `intensity` cahaya setiap frame kamera. Jika tidak dilepas, tombol **Uji Cahaya Redup** (P6) akan langsung tertimpa kembali! Atur `Directional Light` ke `Intensity = 1.3`, `Shadow Type = Soft Shadows`, rotasi `(55, -30, 0)`.
4. Pastikan di bawah `XR Origin → Camera Offset → Main Camera` masih terpasang tag **`MainCamera`**, komponen **`ARCameraManager`**, **`ARCameraBackground`**, dan **`TrackedPoseDriver`**.
5. Pastikan `ARPlaneManager` pada `XR Origin` menggunakan prefab **`AR_Shadow_Plane`** (varian transparan penangkap bayangan agar lantai asli tetap terlihat saat `VirtualCube` menjatuhkan bayangan).

### Langkah 3 — Tambah `VirtualCube` & `EventSystem`
1. **Hierarchy → 3D Object → Cube**, beri nama **`VirtualCube`**.
   - Position: `(0, 0, 1.2)`, Rotation: `(0, 25, 0)`, Scale: `(0.25, 0.25, 0.25)`.
   - Pasang material `Assets/Materials/M_VirtualCube.mat` (*Standard Shader*).
2. **Hierarchy → UI → Event System** *(wajib ada agar ke-5 tombol dapat disentuh di HP)*.

### Langkah 4 — Rakit Canvas HUD & 5 Tombol *Thumb Zone* (P7)
1. **Hierarchy → UI → Canvas**, atur **Canvas Scaler**:
   - `UI Scale Mode`: **Scale With Screen Size**
   - `Reference Resolution`: `X: 1080`, `Y: 1920` (`Match: 0.5`)
2. **HUD Atas (`HUD_Panel` + `HUD_InfoText`)**:
   - Buat **UI → Panel** di bagian atas layar dengan warna gelap semi-transparan.
   - Di dalamnya buat **UI → Text - TextMeshPro** bernama **`HUD_InfoText`** (Font Size `26`, *Auto Size* `16–28`, warna putih, *Alignment Top-Left*).
3. **5 Tombol *Thumb Zone* (Sepertiga Bawah Layar)**:
   - Buat wadah panel di sepertiga bawah layar lalu isi 5 **UI → Button - TextMeshPro**:
     1. **`Btn_SyncCloud`** — teks: `Sync Cloud`
     2. **`Btn_CycleIoT`** — teks: `Ganti Status IoT`
     3. **`Btn_ToggleLight`** — teks: `Uji Cahaya Redup`
     4. **`Btn_ToggleScale`** — teks: `Kunci Skala 1:1`
     5. **`Btn_ResetCube`** — teks: `Reset Posisi Kubus`

### Langkah 5 — Pasang `ARTugas2UnityManager.cs` & Hubungkan Inspector
1. Buat `GameObject` kosong bernama **`Tugas2Manager`**, pasang skrip `Assets/Scripts/ARTugas2UnityManager.cs`.
2. Pada Inspector **`Tugas2Manager`**:
   - `Nama Mahasiswa` & `Nim Mahasiswa`: isi sesuai identitas Anda.
   - `Cloud Endpoint Url`: isi dengan Raw URL file `cloud_status.json` (contoh: `https://raw.githubusercontent.com/<username>/<repo>/<branch>/cloud_status.json`).
   - `Target Cube Renderer` & `Target Cube Transform`: seret **`VirtualCube`**.
   - `Main Directional Light`: seret **`Directional Light`**.
   - `Hud Info Text`: seret **`HUD_InfoText`**.
3. Hubungkan **`OnClick ()`** pada masing-masing tombol ke **`Tugas2Manager → ARTugas2UnityManager`**:
   - `Btn_SyncCloud` → `OnSyncCloudClicked()`
   - `Btn_CycleIoT` → `OnCycleIoTStatusClicked()`
   - `Btn_ToggleLight` → `OnToggleLightClicked()`
   - `Btn_ToggleScale` → `OnToggleScaleLockClicked()`
   - `Btn_ResetCube` → `OnResetCubeFrontClicked()`

### Langkah 6 — Build APK Android
1. **File → Build Settings → Android** → klik **Add Open Scenes** (pastikan **hanya** `Tugas2_P4P7_Scene` yang tercentang).
2. Klik **Build** (atau **Build and Run** jika HP terhubung USB) dengan nama file `Tugas2_[NIM]_[Nama]_ARAdvanced.apk`.

---

## 5. Cara Instalasi & Pengujian di Smartphone Android

### A. Cara Install APK
- **Cara Langsung (Tanpa Kabel):** Salin file `.apk` (`Tugas2_ContohDemo_ARAdvanced.apk`) ke penyimpanan smartphone Android lalu ketuk untuk menginstal (*izinkan instalasi dari sumber tidak dikenal jika diminta*).
- **Cara via USB Debugging (`ADB`):** Aktifkan **Opsi Pengembang → Debugging USB** di HP, hubungkan kabel data USB ke laptop, lalu jalankan:
  ```powershell
  # Cek koneksi perangkat
  & "D:\Unity\Editors\2021.3.45f2\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" devices

  # Install APK langsung ke HP
  & "D:\Unity\Editors\2021.3.45f2\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r "D:\UnityProjects\AR_Lanjut_26\Builds\Tugas2_ContohDemo_ARAdvanced.apk"
  ```

### B. Skenario Uji Coba Fitur (P4 – P7) di Smartphone
| Tombol / Fitur | Aksi Uji di Smartphone | Hasil yang Diharapkan pada HUD & Objek 3D |
| :--- | :--- | :--- |
| **1. `Sync Cloud` (P4)** | Ketuk saat internet aktif vs saat WiFi/Data dimatikan (atau repo berstatus Private). | • **Repo Public + Online:** status `SYNC #1 (<latensi> ms)`, nilai alarm/suhu/pesan terbaca dari `cloud_status.json`.<br>• **Offline / Repo Private:** otomatis masuk mode `OFFLINE CACHE` tanpa membuat aplikasi hang/crash. |
| **2. `Ganti Status IoT` (P5)** | Ketuk berulang kali (`AMAN` → `SIAGA` → `DARURAT` → `AMAN`). | Warna `VirtualCube` berubah **Hijau** (`26.5°C`) → **Oranye** (`33.8°C`) → **Merah** (`41.2°C`), status HUD ikut berubah dan tidak tertimpa balik otomatis. |
| **3. `Uji Cahaya Redup` (P6)** | Ketuk untuk toggle terang ↔ redup sambil menggerakkan kamera. | Intensitas `Directional Light` berubah `1.30 ↔ 0.35`, tag HUD berubah `TERANG ↔ REDUP`, dan `FPS Min` di-reset untuk pengukuran ulang. |
| **4. `Kunci Skala 1:1` (P7)** | Ketuk untuk toggle mode skala. | Skala `VirtualCube` terkunci di **`0.25 m` (`TERKUNCI 1:1`)** atau berubah ke **`0.36 m` (`BEBAS`)**. |
| **5. `Reset Posisi Kubus` (P7)** | Arahkan kamera ke area kosong lalu ketuk tombol reset. | `VirtualCube` langsung berpindah ke **`1.2 m`** tepat di depan posisi kamera saat ini. |

> **Catatan tentang `cloud_status.json` & Keamanan:**
> Repositori ini menggunakan `.gitignore` Unity resmi sehingga folder `Library/`, `Temp/`, `obj/`, `Builds/`, dan `*.apk` tidak ikut terunggah. Jangan pernah menyimpan token GitHub (`ghp_...`) di dalam kode C# atau `cloud_status.json`. Jika repo berstatus **Private**, endpoint Raw GitHub akan ditolak tanpa otentikasi dan aplikasi akan otomatis mendemonstrasikan mode **`OFFLINE CACHE`**. Untuk menguji sinkronisasi online langsung dari HP, ubah visibilitas repo menjadi **Public** sementara atau arahkan `cloudEndpointUrl` ke endpoint JSON publik.
