# Auto Shutdown Timer

Utilitas Windows untuk mematikan komputer otomatis (timer, jadwal harian, idle) supaya monitor tidak terkena burn-in. Sebelum mati, pekerjaan yang belum tersimpan disimpan otomatis.

| Timer | Jadwal | Idle | Simpan |
|---|---|---|---|
| ![Timer](docs/screenshots/timer.png) | ![Jadwal](docs/screenshots/jadwal.png) | ![Idle](docs/screenshots/idle.png) | ![Simpan](docs/screenshots/simpan.png) |

## Fitur

- **Timer** 1 menit sampai 24 jam: shutdown, restart, sleep, hibernate, atau matikan layar saja. Jeda, lanjut, batal, dan tunda 15 menit dari jendela peringatan.
- **Jadwal harian** per hari dalam seminggu.
- **Idle**: aksi setelah tidak ada input keyboard/mouse; opsi tidak menghitung saat media memutar suara; matikan layar saja lebih cepat dari shutdown.
- **Simpan otomatis sebelum mati**: Word, Excel, PowerPoint (COM), Notepad, Notepad++, VS Code. File bernama disimpan di tempatnya; file baru masuk ke `D:\AutoSave\tanggal_jam\Aplikasi\`. Jika ada yang gagal, shutdown bisa dibatalkan (default) atau tetap lanjut. Laporan tersedia dari tray.
- Peringatan hitung mundur 15 sampai 120 detik yang bisa dibatalkan.
- Tray, mulai bersama Windows, hotkey global (default Ctrl+Alt+S mulai, Ctrl+Alt+C batal), riwayat aksi, tema gelap/terang/ikut sistem, bahasa Indonesia/Inggris.
- Satu instance, pengaturan tersimpan atomik, timer yang berjalan pulih setelah aplikasi dibuka ulang. Tidak ada koneksi jaringan.

## Pasang

Unduh dari [Releases](https://github.com/Bayu-Pasifik/auto-shutdown-timer/releases):

- `AutoShutdownTimer-<versi>-win-x64-portable.zip` — ekstrak lalu jalankan `AutoShutdownTimer.exe` (self-contained, tanpa perlu .NET).

Pengaturan ada di `%APPDATA%\AutoShutdownTimer\`.

## Batasan yang perlu diketahui

- Simpan otomatis adalah upaya terbaik, bukan jaminan. Aplikasi lain tidak didukung; dokumen read-only dilaporkan gagal.
- Untuk Notepad++ dan VS Code, tab yang tidak aktif hanya aman bila fitur pemulihan (snapshot / hot exit) aktif; aplikasi memberi tahu bila tidak.
- Peringatan memakai jendela biasa di atas semua jendela; belum diuji di atas game fullscreen eksklusif.
- Diuji di Windows 11. Windows 10 belum diuji.

## Build

Butuh .NET 8 SDK, Windows 10/11.

```
dotnet build
dotnet test
dotnet run --project src/AutoShutdownTimer.App
.\build-release.ps1 -Version 1.1.0   # dist\: exe tunggal + zip (+ installer bila Inno Setup terpasang)
```

Variabel lingkungan untuk uji: `AST_SETTINGS` (path pengaturan), `AST_DRY_RUN` (path log; aksi daya hanya dicatat), `AST_FAKE_IDLE` (path file berisi detik idle).

Situs: [bayu-pasifik.github.io/auto-shutdown-timer](https://bayu-pasifik.github.io/auto-shutdown-timer/)

Dokumen: [PRD](PRD.md) · [TASK](TASK.md) · [DESIGN](DESIGN.md) · [CHANGELOG](CHANGELOG.md) · [prototype GUI](gui-prototype.html)
