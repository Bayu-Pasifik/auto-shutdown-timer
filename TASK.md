# TASK — Auto Shutdown Timer

Legenda: `[ ]` belum · `[~]` sedang · `[x]` selesai. Estimasi: S (≤2 jam), M (≤1 hari), L (>1 hari).

## Fase 0 — Setup

- [x] T0.1 Buat solusi .NET 8 WPF `AutoShutdownTimer`, struktur folder (`Core`, `Services`, `UI`, `Tests`). (S)
- [x] T0.2 Inisialisasi git, `.gitignore` untuk .NET, README singkat. (S)
- [x] T0.3 Tambah proyek test xUnit. (S)
- [x] T0.4 Konfigurasi `Directory.Build.props`: nullable aktif, analyzer, warnings as errors. (S)

## Fase 1 — Core (tanpa UI)

- [x] T1.1 `PowerActionService`: Shutdown, Restart, Sleep, Hibernate, MonitorOff via P/Invoke (`ExitWindowsEx`, `SetSuspendState`, `SendMessage SC_MONITORPOWER`). Mengambil privilege `SeShutdownPrivilege`. (M)
- [x] T1.2 Abstraksi `IPowerActionService` agar bisa di-mock di test. (S)
- [x] T1.3 `CountdownTimer`: berbasis waktu akhir absolut, event `Tick`, `WarningStarted`, `Elapsed`; mendukung start, pause, resume, cancel, postpone. (M)
- [x] T1.4 Tangani resume dari sleep (`SystemEvents.PowerModeChanged`) dan perubahan jam sistem (FR1, FR2). (M)
- [x] T1.5 `IdleMonitor` dengan `GetLastInputInfo`, polling 5 detik, ambang menit dapat diatur. (M)
- [x] T1.6 `ScheduleService`: jadwal harian + hari aktif, hitung kejadian berikutnya, tahan terhadap DST/jam berubah. (M)
- [x] T1.7 `SettingsStore`: baca/tulis JSON atomik di `%APPDATA%`, versi skema, default aman bila file rusak. (M)
- [x] T1.8 Persistensi timer aktif (waktu akhir + aksi) dan pemulihan saat startup (F8). (S)
- [x] T1.9 Unit test: timer (fake clock), jadwal, idle (fake provider), settings (file korup). (M)

## Fase 2 — UI Utama

- [x] T2.1 Jendela utama: tampilan hitung mundur besar, tombol Mulai/Jeda/Batal, pilihan preset dan durasi kustom. (M)
- [x] T2.2 Pemilih aksi akhir (Shutdown/Restart/Sleep/Hibernate/Layar mati). (S)
- [x] T2.3 Tab/section Jadwal harian dengan pemilih jam dan hari. (M)
- [x] T2.4 Tab/section Idle dengan slider menit dan toggle. (S)
- [x] T2.5 Halaman Pengaturan: autostart, durasi peringatan, force close, tema, bahasa. (M)
- [x] T2.6 Validasi input (FR7) dengan pesan error inline. (S)
- [x] T2.7 Tema gelap default + terang + ikuti sistem; DPI aware. (M)

## Fase 3 — Tray dan Peringatan

- [x] T3.1 Ikon tray, tooltip sisa waktu (update tiap detik saat < 1 jam, tiap menit sebelumnya). (M)
- [x] T3.2 Menu tray: preset cepat, batalkan, buka, keluar. Minimize-to-tray saat jendela ditutup. (M)
- [x] T3.3 Jendela peringatan topmost dengan hitung mundur, tombol Batalkan dan Tunda 15 menit, bunyi pendek (FR4). (M)
- [x] T3.4 Single instance dengan Mutex; instance kedua memfokuskan yang pertama (FR3). (S)
- [x] T3.5 Autostart via `HKCU\...\Run` atau Startup Task; mulai minimized ke tray (F7). (S)
- [ ] T3.6 Tes manual: peringatan muncul di atas game/video fullscreen. (S)

## Fase 3b — Simpan Pekerjaan Otomatis (F14–F19)

- [x] T3b.1 `AutoSaveCoordinator`: dijalankan setelah peringatan habis, sebelum aksi akhir; batas total 60 dtk; menghasilkan `SaveReport`. (M)
- [x] T3b.2 Interface `IAppSaver` per aplikasi: `Detect()`, `HasUnsaved()`, `Save(targetFolder)`. (S)
- [x] T3b.3 `FolderService`: buat `D:\AutoSave\<yyyy-MM-dd_HHmm>\<App>\`; fallback ke `%USERPROFILE%\Documents\AutoSave` bila D: tidak ada; nama file unik. (S)
- [x] T3b.4 `OfficeSaver` (Word/Excel/PowerPoint) via COM: file bernama = `Save()`, file baru = `SaveAs` ke folder AutoSave. (L)
- [x] T3b.5 `EditorWindowSaver` untuk Notepad/Notepad++/VS Code: deteksi `*`/`●` di judul, fokus jendela, Ctrl+S, tangani dialog Save As dengan mengetik path (WM_SETTEXT diabaikan dialog Win11). (L) — diuji nyata hanya di Notepad; Notepad++ tidak terpasang dan VS Code belum diuji.
- [x] T3b.6 Pastikan hot-exit VS Code dan session snapshot Notepad++ aktif; laporkan bila tidak. (S)
- [x] T3b.7 Penanganan dialog tak terduga dengan timeout per aplikasi (10 dtk); tidak pernah menekan "Replace/Timpa". (M)
- [x] T3b.8 Kebijakan gagal (F18): batalkan shutdown + toast, atau lanjut. (S)
- [x] T3b.9 Laporan hasil (F17): tampilkan di jendela peringatan ("Menyimpan 3/4…") dan simpan `report.json` + `report.txt` di folder AutoSave; buka dari tray. (M)
- [x] T3b.10 UI tab "Simpan": toggle, folder tujuan, daftar aplikasi, kebijakan gagal, tombol "Buka folder AutoSave". (M)
- [ ] T3b.11 Tes: tiap saver dengan dokumen bernama, dokumen baru, dokumen kosong, dialog tak terduga, aplikasi tidak responsif. Uji di VM. (L) — sebagian: unit test coordinator/folder/policy + uji nyata Word (baru, lama, hanya-baca), Excel, PowerPoint, Notepad (baru, lama), end-to-end timer. Juga diuji nyata (2026-12-06, harness di luar repo): Notepad kosong/tanpa perubahan dilewati tanpa membuat file; app palsu tidak responsif menghasilkan `Failed` dalam 8,2 dtk, laporan tertulis, tidak macet; app palsu dengan MessageBox error saat Ctrl+S menghasilkan `Failed` dalam 8,2 dtk, tidak ada tombol ditekan (dialog dibiarkan terbuka). Belum: dokumen kosong di Word/Excel/PowerPoint, dialog tak terduga pada aplikasi sungguhan, dan uji di VM.
- [x] T3b.12 Tombol "Simpan sekarang" manual untuk uji tanpa shutdown. (S)

## Fase 4 — Fitur Tambahan (v1.1)

- [x] T4.1 Hotkey global (`RegisterHotKey`), dapat dikonfigurasi, deteksi konflik. (M)
- [x] T4.2 Deteksi media diputar (audio session via NAudio/CoreAudio) untuk menunda idle (F10). (M)
- [x] T4.3 Matikan layar saat idle terpisah dari shutdown (F11). (M)
- [x] T4.4 Riwayat aksi (log JSON ringan + tampilan daftar) (F12). (S)
- [x] T4.5 Lokalisasi Indonesia/Inggris (tabel string di Core, kamus resource untuk XAML, ganti bahasa langsung). (M)

## Fase 5 — Kualitas

- [x] T5.1 Uji akurasi: 20 kali timer 1 menit, ukur selisih, target ±2 detik. (S)
- [ ] T5.2 Uji sleep/resume, ganti jam sistem, kunci layar, remote desktop. (M)
- [x] T5.3 Uji pembatalan di detik terakhir dan tunda berulang. (S)
- [x] T5.4 Profil memori/CPU saat idle di tray (target < 60 MB, ~0% CPU). (S)
- [ ] T5.5 Uji di Windows 10 dan 11, DPI 100/150/200%. (M)
- [x] T5.6 Pastikan tidak ada koneksi jaringan keluar. (S)

## Fase 6 — Rilis

- [x] T6.1 Ikon aplikasi dan aset (ico multi-ukuran). (S)
- [x] T6.2 Build single-file self-contained + installer (Inno Setup/MSIX). (M)
- [x] T6.3 Versi 1.0.0, changelog, README dengan tangkapan layar. (S)
- [x] T6.4 Rilis di GitHub Releases. (S)

## Checklist Uji Manual (sisa)

Dikerjakan manual; centang item induk di atas setelah semua butir terpenuhi.

**T3.6 — peringatan di atas fullscreen**
- [ ] Mulai timer 1 menit, putar video fullscreen (browser/pemutar); jendela peringatan muncul di atas.
- [ ] Ulangi dengan game fullscreen (borderless dan exclusive).
- [ ] Tombol Batalkan dan Tunda 15 menit dapat diklik, lalu fokus kembali ke video/game.

**T5.2 — sleep, jam, kunci layar, remote desktop**
- [ ] Sleep saat timer berjalan, lalu resume: sisa waktu benar dan tidak shutdown prematur.
- [ ] Ganti jam sistem maju dan mundur (butuh admin): timer tidak loncat atau macet.
- [ ] Kunci layar (Win+L) saat timer berjalan: peringatan dan aksi tetap berjalan.
- [ ] Sesi remote desktop: peringatan terlihat, aksi berjalan.

**T5.5 — versi Windows dan DPI**
- [ ] Windows 11: UI utuh di DPI 100%, 150%, 200%.
- [ ] Windows 10: UI utuh di DPI 100%, 150%, 200%.
- [ ] Tray, jendela peringatan, dan dialog tidak terpotong atau buram di tiap DPI.

**T3b.11 — sisa**
- [ ] Dokumen kosong di Word, Excel, PowerPoint.
- [ ] Dialog tak terduga pada aplikasi sungguhan.
- [ ] Seluruh skenario diulang di VM.

## Urutan Prioritas

MVP = Fase 0 → 1 → 2 → 3 → 3b (mulai dari Office + Notepad, lalu perluas). Setelah itu Fase 5 sebelum rilis 1.0; Fase 4 masuk 1.1.

## Definition of Done

- Semua unit test hijau, analyzer bersih.
- Kriteria keberhasilan PRD bagian 8 terpenuhi.
- Diuji manual sampai komputer benar-benar mati oleh timer, jadwal, dan idle.
