# Panduan Latihan & Praktikum Mandiri — Augmented Reality Advanced (`RKK-0601`)

Dokumen ini adalah panduan belajar mandiri langkah demi langkah bagi mahasiswa STMIK IKMI Cirebon agar dapat berlatih **Pertemuan 1 s.d. Pertemuan 7** secara terstruktur menggunakan repositori [`https://github.com/oci-cmd/ar-advanced-26`](https://github.com/oci-cmd/ar-advanced-26), baik pada laptop spesifikasi standar (**Unity 3D**) maupun laptop keterbatasan penyimpanan/RAM (**PlayCanvas WebAR** untuk P4–P7).

---

## 1. Persiapan Awal di Laptop Mahasiswa

1. **Install Git CLI** (`https://git-scm.com/`) dan **VS Code** (`https://code.visualstudio.com/`).
2. **Untuk Jalur Unity (P1–P3 & Opsional P4–P7)**:
   - Install **Unity Hub** + **Unity `2021.3.45f2 LTS`** dengan modul **Android Build Support** (*OpenJDK, Android SDK & NDK Tools*).
   - Pastikan ruang kosong drive `D:\` minimal **15 GB**, gunakan template **3D Core (Built-in Render Pipeline)**, dan **jangan membuat proyek Unity baru tiap minggu** — cukup tambah *Scene* baru di dalam 1 proyek yang sama.
3. **Untuk Jalur Alternatif PlayCanvas (Khusus P4–P7 bila laptop terbatas)**:
   - Tidak perlu menginstall Unity/SDK (`0 GB` instalasi). Cukup gunakan browser Chrome/Edge dan akun gratis di `https://playcanvas.com/`.
4. **Siapkan Smartphone Android**:
   - Mendukung minimal **Android 7.0 Nougat (API 24+)** (boleh *ARCore* maupun *Non-ARCore* seperti realme C53, Redmi, Vivo seri Y, OPPO seri A, Infinix).

---

## 2. Alur Latihan Mandiri Per Pertemuan

### Tahap 1 — Praktikum 1 (`branch: praktikum-1`)
- **Tujuan Inti**: Menempatkan objek uji (kubus biru `0.1 m`) di permukaan nyata tanpa marker, serta memahami arsitektur **3-Tier Auto-Fallback** (`ARCore SLAM` → `Gyro+WebCam` → `AccelTouch+WebCam`).
- **Langkah Latihan Sendiri**:
  1. Jalankan `git checkout praktikum-1` dan buka `Assets/Scenes/P1_ARBasicsScene.unity`.
  2. Pelajari dua skrip inti: `Assets/Scripts/ARNonARCoreFallback.cs` & `Assets/Scripts/TapToPlaceObject.cs`.
  3. Verifikasi di **Project Settings**: `ARCore Requirement = Optional`, `Minimum API = 24`, `IL2CPP (ARMv7 + ARM64)`, `OpenGLES3`, `Active Input Handling = Both`, serta `AR Session -> Attempt Update = false`.
- **Checklist Hasil di HP**:
  - [ ] Tidak muncul popup *Google Play Services for AR* (*"Perangkat Anda tidak kompatibel"*).
  - [ ] Kamera belakang tampil penuh; mengetuk lantai memunculkan/memindahkan kubus biru `0.1 m`.

### Tahap 2 — Praktikum 2 (`branch: praktikum-2`)
- **Tujuan Inti**: Membedah **AR Pipeline** secara *real-time* (seperti *oscilloscope*): FPS, `Tracking State`, `Failure Reason`, koordinat posisi/rotasi (`3-DoF` vs `6-DoF`), skor fitur piksel kamera, guncangan IMU (`ΔG`), dan sumbu koordinat 3D (`X` Merah, `Y` Hijau, `Z` Biru).
- **Langkah Latihan Sendiri**:
  1. Jalankan `git checkout praktikum-2` dan buka `Assets/Scenes/P2_TrackingDiagnosticsScene.unity`.
  2. Bandingkan kode `Assets/Scripts/ARPipelineMonitor.cs` dan `TapToPlaceObject.cs` (yang otomatis memasang `P2_SpatialGizmo` 3-sumbu X/Y/Z).
- **Checklist 4 Uji CBL di HP**:
  - [ ] **Lantai/Meja Bertekstur**: Panel HUD berubah **HIJAU** (`[OK]`); angka `Rotasi (P/Y/R)` berubah saat HP dimiringkan; kubus memiliki 3 batang sumbu X/Y/Z.
  - [ ] **Ayun Cepat**: Panel HUD berubah **KUNING** (`ExcessiveMotion`, `ΔG >= 0.48 G`).
  - [ ] **Dinding Polos**: Panel HUD berubah **MERAH** (`InsufficientFeatures`, `Skor Fitur < 18%`).
  - [ ] **Tutup Lensa 3–5 Detik lalu Buka**: Berubah **MERAH** (`CameraCovered`) → **BIRU** (`Relocalizing`) → **HIJAU** dan menampilkan durasi `Relokalisasi Akhir`.

### Tahap 3 — Praktikum 3 (`branch: praktikum-3`)
- **Tujuan Inti**: Menerapkan **Visual Realism & Shader AR**: bayangan transparan pada lantai nyata (`ARShadowReceiver.shader`), oklusi Z-Buffer (`DepthMask.shader`), dan adaptasi cahaya real-time (`ARLightEstimator.cs`).
- **Langkah Latihan Sendiri**:
  1. Jalankan `git checkout praktikum-3` dan buka `Assets/Scenes/P3_ShaderRenderingScene.unity`.
  2. Pelajari `Assets/Shaders/ARShadowReceiver.shader`, `Assets/Shaders/DepthMask.shader`, dan `Assets/Scripts/ARLightEstimator.cs`.
  3. Periksa `Project Settings -> Quality (Medium Android)`: pastikan `Soft Shadows`, `High Shadow Resolution`, dan `Shadow Distance = 12`.
- **Checklist 3 Uji Grafis di HP**:
  - [ ] **Shadow Receiver**: Di bawah kubus jatuh bayangan gelap transparan tanpa menutupi motif lantai asli.
  - [ ] **DepthMask**: Ketuk di belakang cincin oranye (atau tekan tombol **`Uji DepthMask`**) → separuh kubus terpotong vertikal/lengkung rapi di belakang tiang tak kasat mata (`Z = 1.5 m`).
  - [ ] **Light Estimation**: Arahkan ke ruangan terang lalu sudut gelap → angka `Cahaya Kamera %` & `Light Intensity` di HUD berubah dan warna biru kubus ikut meredup/terang.

### Tahap 4 — Tugas 2 Terpadu P4–P7 (`branch: tugas-2-p4-p7` atau Jalur Alternatif PlayCanvas)
- **Tujuan Inti**: Integrasi **Cloud JSON Sync + Offline Cache (P4)**, **Simulasi IoT Suhu & Kelembapan (P5)**, **Eksperimen Cahaya & FPS Min (P6)**, serta **UX Ergonomi Thumb Zone & Kunci Skala 1:1 (P7)**.
- **Dua Jalur yang Tersedia (Output Identik)**:
  1. **Jalur Unity (`branch: tugas-2-p4-p7`)**: Buka `Assets/Scenes/Tugas2_P4P7_Scene.unity` dan pelajari `Assets/Scripts/ARTugas2UnityManager.cs` + `cloud_status.json`.
  2. **Jalur PlayCanvas WebAR (`https://playcanvas.com/`)**: Untuk laptop dengan spesifikasi terbatas; ikuti modul `P4`–`P7 PlayCanvas` (wajib centang `Settings -> Rendering -> Transparent Canvas`).
- **Checklist Output Wajib Tugas 2 (Harus Sama di Unity & PlayCanvas)**:
  - [ ] **`Sync Cloud`**: Terhubung ke `cloud_status.json` (`SYNC #N (ms)`) atau otomatis pindah ke `OFFLINE CACHE` bila tanpa internet/akses ditolak.
  - [ ] **`Status IoT`**: Berputar `AMAN` Hijau (`26.5°C, 58%`) → `SIAGA` Oranye (`33.8°C, 67%`) → `DARURAT` Merah (`41.2°C, 74%`).
  - [ ] **`Uji Cahaya`**: `TERANG` (`1.30`) ↔ `REDUP` (`0.35`) dengan reset `FPS Min`.
  - [ ] **`Kunci Skala 1:1` & `Reset`**: Skala terkunci `0.25 m` vs skala bebas `0.36 m`, dan reset menempatkan kubus `1.2 m` di depan kamera.

---

## 3. Troubleshooting Cepat Latihan Mandiri

| Gejala | Penyebab Umum | Solusi Cepat |
| :--- | :--- | :--- |
| Muncul popup Play Store *"Perangkat Anda tidak kompatibel"* | `ARCore = Required` atau `Attempt Update` masih dicentang. | Ubah `ARCore Requirement = Optional` dan set `AR Session -> Attempt Update = false`. |
| Kamera belakang gelap / terpotong bar hitam saat build APK | Izin kamera ditolak atau versi lama skrip fallback terpasang. | Beri izin Kamera Android dan gunakan `ARNonARCoreFallback.cs` terbaru dari repo ini. |
| Angka `Rotasi (P/Y/R)` di P2 diam di `0,0°` | HP memakai gyro virtual statis. | Pastikan menggunakan `ARNonARCoreFallback.cs` versi P2/P3 yang auto-switch ke `Fallback_AccelTilt+WebCam` setelah `1.5 dtk`. |
| Bayangan kubus `10 cm` tidak terlihat di P3 | `Shadow Resolution = Low` atau `Shadow Bias` terlalu besar (`0.05`). | Set `Quality Medium -> High Shadow Resolution`, `Shadow Distance = 12`, dan `shadowBias = 0.004`. |
| Teks HUD blank/kotak di Tugas 2 Unity | `TMP Essential Resources` belum diimpor. | Klik menu **Window → TextMeshPro → Import TMP Essential Resources** sebelum Build APK. |
| Git push gagal karena file terlalu besar (`>100 MB`) | Folder `Library/` atau file `*.apk` ikut di-stage Git. | Pastikan file `.gitignore` ada di root proyek dan jalankan `git rm -r --cached Library Builds`. |
