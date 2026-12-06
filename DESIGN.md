# DESIGN — Auto Shutdown Timer

Versi: 1.0 · Pendamping `PRD.md` dan `TASK.md`

## 1. Prinsip Desain

1. Aman dulu: tidak ada shutdown tanpa peringatan; pembatalan selalu mudah.
2. Cepat: dari tray, mulai timer dalam ≤ 2 klik.
3. Layar-ramah: tema gelap default, tanpa elemen statis terang yang besar (aplikasi ini sendiri tidak boleh ikut membakar layar).
4. Minimal: satu jendela kecil, tidak ada wizard.

## 2. Arsitektur

```
UI (WPF)  ──►  ViewModels (MVVM)  ──►  Core Services
 MainWindow       MainViewModel          CountdownTimer
 WarningWindow    SettingsViewModel      ScheduleService
 TrayIcon         ScheduleViewModel      IdleMonitor
                                         PowerActionService (P/Invoke)
                                         SettingsStore (JSON)
                                         HotkeyService, MediaDetector (v1.1)
```

- Pola MVVM; `CommunityToolkit.Mvvm` untuk binding/command.
- Semua layanan di balik interface agar bisa diuji dengan fake.
- `IClock` disuntikkan agar timer dan jadwal bisa diuji tanpa menunggu.
- Satu `TimerCoordinator` memegang sumber kebenaran: sumber pemicu (Timer / Jadwal / Idle) → memunculkan fase `Warning` → `Executing`.

## 3. Mesin Status

```
Idle ──start──► Running ──pause──► Paused ──resume──► Running
  ▲               │ │
  │               │ └─sisa ≤ warnSec─► Warning ──cancel──► Idle
  │               │                        │ └─postpone──► Running (+15 mnt)
  └──cancel───────┘                        └─habis──► Executing ──► (OS mati)
```

Pemicu `Idle`-mode dan `Jadwal` masuk ke state `Warning` langsung saat kondisi terpenuhi (tanpa lewat `Running`).

## 4. Model Data

`settings.json` (`%APPDATA%\AutoShutdownTimer\`):

```json
{
  "schemaVersion": 1,
  "defaultAction": "Shutdown",
  "warningSeconds": 60,
  "forceCloseApps": true,
  "autostart": true,
  "theme": "dark",
  "language": "id",
  "presetsMinutes": [15, 30, 60, 90, 120],
  "schedule": { "enabled": true, "time": "23:30", "days": ["Mon","Tue","Wed","Thu","Fri","Sat","Sun"], "action": "Shutdown" },
  "idle": { "enabled": false, "minutes": 30, "pauseWhenMediaPlaying": true, "action": "Shutdown" },
  "autoSave": { "enabled": true, "folder": "D:\\AutoSave", "onFailure": "cancelShutdown", "timeoutPerAppSec": 10, "apps": ["winword","excel","powerpnt","notepad","notepad++","code"] },
  "hotkeys": { "start": "Ctrl+Alt+S", "cancel": "Ctrl+Alt+C" },
  "activeTimer": { "endsAtUtc": "2026-12-06T16:30:00Z", "action": "Shutdown" }
}
```

`activeTimer` bernilai `null` bila tidak ada timer. Penulisan atomik (tulis ke file temp lalu ganti).

## 5. Detail Teknis Kunci

| Kebutuhan | Pendekatan |
|-----------|-----------|
| Shutdown/Restart | `ExitWindowsEx(EWX_SHUTDOWN \| EWX_POWEROFF [\| EWX_FORCEIFHUNG])` setelah mengaktifkan `SeShutdownPrivilege` |
| Sleep/Hibernate | `SetSuspendState(hibernate, force:false, disableWakeEvent:false)` |
| Matikan layar | `SendMessage(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, 2)` |
| Idle | `GetLastInputInfo` vs `Environment.TickCount64` (hati-hati overflow 32-bit) |
| Resume sleep | `SystemEvents.PowerModeChanged` (Resume) lalu hitung ulang sisa waktu |
| Single instance | `Mutex` bernama global + pesan untuk fokus jendela pertama |
| Autostart | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` dengan argumen `--tray` |
| Peringatan di atas fullscreen | `Topmost = true`, `ShowActivated`, plus notifikasi toast cadangan |
| Hotkey | `RegisterHotKey` pada jendela tersembunyi |

## 5b. Simpan Pekerjaan Otomatis

Urutan pada akhir timer: `Warning` habis → `Saving` → `Executing`.

```
Warning ──habis──► Saving ──semua OK──► Executing
                      │
                      └─ada gagal──► kebijakan: Batal (kembali Idle + toast) | Lanjut Executing
```

Alur `AutoSaveCoordinator`:
1. Daftar proses/jendela aplikasi yang ada di `autoSave.apps`.
2. Untuk tiap aplikasi, `IAppSaver.HasUnsaved()`; lewati bila bersih.
3. Dokumen bernama: simpan di tempat asal. Dokumen baru: `SaveAs` ke `D:\AutoSave\<yyyy-MM-dd_HHmm>\<App>\<judul>_<HHmmss>.<ext>`.
4. Timeout 10 detik per aplikasi, 60 detik total.
5. Tulis `report.json` dan `report.txt` di folder sesi; tampilkan ringkasan di jendela peringatan.

Contoh hasil:

```
D:\AutoSave\2026-12-06_2330\
├─ Word\Dokumen1_233012.docx
├─ Notepad\Untitled_233015.txt
├─ report.txt
└─ report.json
```

Implementasi per aplikasi:

| Aplikasi | Metode |
|----------|--------|
| Word/Excel/PowerPoint | COM Automation (`Documents`, `Saved`, `Save`, `SaveAs2`) |
| Notepad, Notepad++, VS Code | Win32: deteksi `*`/`●` di judul, Ctrl+S, ketik path di dialog Save As (kontrol dialog Win11 tidak terbaca sebagai Edit/Button di UI Automation) |
| Lainnya (opsional) | Heuristik judul jendela + Ctrl+S, dengan peringatan "upaya terbaik" |

Batasan: aplikasi yang tidak punya dokumen lokal (browser, game) tidak disimpan. Auto-save adalah upaya terbaik, bukan jaminan; hasil selalu dilaporkan.

## 6. Desain UI

> Prototype GUI interaktif: buka `gui-prototype.html` di browser (jendela utama, pengaturan, peringatan, tray). Wireframe ASCII di bawah hanya sketsa; prototype adalah acuan visual.

### 6.1 Palet (tema gelap)

| Peran | Warna |
|-------|-------|
| Latar | `#121212` |
| Permukaan | `#1C1C1E` |
| Teks utama | `#E6E6E6` (bukan putih murni, kurangi beban layar) |
| Teks sekunder | `#9A9AA0` |
| Aksen | `#4F9DFF` |
| Peringatan | `#FFB020` |
| Bahaya/Batal | `#FF5A5F` |

Font: Segoe UI Variable. Angka hitung mundur: Segoe UI Light 56 pt, tabular.

### 6.2 Jendela Utama (360 × 480, tidak bisa di-resize)

```
┌──────────────────────────────────┐
│ Auto Shutdown Timer          ⚙  ─ ✕│
├──────────────────────────────────┤
│ [ Timer ] [ Jadwal ] [ Idle ]     │
│                                   │
│            00:59:12               │
│        Shutdown pukul 23:14       │
│                                   │
│  [15m] [30m] [60m] [90m] [120m]   │
│  Kustom:  [ 01 ] jam [ 00 ] mnt   │
│                                   │
│  Aksi:  ( Shutdown            ▾ ) │
│                                   │
│  [   Mulai   ]   [  Batalkan  ]   │
└──────────────────────────────────┘
```

- Saat berjalan, preset dan kustom dinonaktifkan; tombol berubah menjadi Jeda / Batalkan.
- Tab Jadwal: toggle aktif, pemilih jam, 7 chip hari (Sen–Min), pilihan aksi.
- Tab Idle: toggle, slider 5–180 menit, checkbox "Jangan hitung saat media diputar".
- Pengaturan (ikon ⚙): panel geser dengan autostart, durasi peringatan, force close, tema, bahasa, hotkey.

### 6.3 Jendela Peringatan (320 × 160, topmost, tengah layar)

```
┌────────────────────────────┐
│ ⚠  Komputer akan mati       │
│        dalam 00:42          │
│  Simpan pekerjaan Anda.     │
│ [ Tunda 15 menit ] [ Batal ]│
└────────────────────────────┘
```

- Warna aksen amber; tombol Batal fokus default (Enter = batal, mencegah aksi tak sengaja).
- Bunyi pendek di awal dan 10 detik terakhir.
- Latar tidak memakai putih terang.

### 6.4 Tray

- Ikon: lingkaran bergaris waktu; warna berubah (abu = tidak aktif, biru = berjalan, amber = peringatan).
- Tooltip: "Shutdown dalam 59:12" atau "Tidak ada timer".
- Menu: `Mulai 30 menit` · `Mulai 60 menit` · `Mulai 90 menit` · `Batalkan timer` · `Buka` · `Keluar`.
- Klik ganda: buka jendela utama.

## 7. Aksesibilitas

- Navigasi penuh keyboard; urutan tab logis.
- `AutomationProperties.Name` pada semua kontrol.
- Kontras teks ≥ 4.5:1.
- Peringatan juga memicu toast Windows (terbaca screen reader).

## 8. Penanganan Error

| Kondisi | Perilaku |
|---------|----------|
| `settings.json` rusak | Pindahkan ke `.bak`, muat default, tampilkan toast |
| Gagal memanggil API shutdown | Tampilkan error, coba cadangan `shutdown /s /t 0`, catat di log |
| Waktu akhir sudah lewat saat startup | Peringatan 10 detik lalu eksekusi, atau tanya pengguna bila selisih > 10 menit |
| Hotkey sudah dipakai aplikasi lain | Beri tahu, minta pilih kombinasi lain |

## 9. Struktur Folder

```
AutoShutdownTimer/
├─ src/
│  ├─ AutoShutdownTimer.Core/        (timer, jadwal, idle, power, settings)
│  ├─ AutoShutdownTimer.App/         (WPF: views, viewmodels, tray, resources)
│  └─ AutoShutdownTimer.Tests/       (xUnit)
├─ installer/
├─ PRD.md  TASK.md  DESIGN.md
└─ README.md
```

## 10. Strategi Pengujian

- Unit: `CountdownTimer`, `ScheduleService`, `IdleMonitor`, `SettingsStore` dengan `IClock` palsu.
- Integrasi manual: skenario sleep/resume, kunci layar, ganti jam, RDP.
- Uji eksekusi nyata di VM Windows sebelum di PC utama.
- Tanpa telemetri; tidak ada akses jaringan.
