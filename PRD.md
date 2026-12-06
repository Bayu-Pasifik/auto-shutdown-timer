# PRD — Auto Shutdown Timer (Windows)

Versi: 1.0 · Tanggal: 2026-12-06 · Status: Draft

## 1. Latar Belakang

Monitor pengguna sudah mengalami burn-in (gambar bayangan permanen) akibat layar menampilkan konten statis terlalu lama, misalnya saat komputer ditinggal menyala. Burn-in tidak bisa diperbaiki, jadi pencegahan adalah satu-satunya solusi. Aplikasi ini memastikan komputer dan layar mati otomatis sesuai aturan yang diatur pengguna, tanpa harus ingat mematikan manual.

## 2. Tujuan

- Mematikan komputer secara otomatis lewat timer hitung mundur, jadwal harian, atau kondisi idle.
- Meminimalkan waktu layar menampilkan gambar statis.
- Ringan, berjalan di system tray, tidak mengganggu pemakaian normal.
- Tidak boleh mematikan komputer secara mengejutkan tanpa peringatan (kecuali pengguna memilih demikian).

### Non-tujuan (v1)

- Kontrol multi-komputer / jarak jauh.
- Deteksi konten layar atau analisis piksel.
- Dukungan macOS / Linux / Android.
- Monitoring kesehatan panel monitor.

## 3. Pengguna

Satu persona: pemilik PC desktop Windows 11 dengan monitor OLED/IPS rentan burn-in, sering meninggalkan PC menyala (menonton, mengunduh, tertidur). Familiar dengan aplikasi tray sederhana.

## 4. Fitur

### 4.1 Wajib (MVP)

| ID | Fitur | Deskripsi |
|----|-------|-----------|
| F1 | Timer hitung mundur | Pilih preset (15, 30, 60, 90, 120 menit) atau durasi kustom (jam:menit). Mulai, jeda, batalkan. |
| F2 | Aksi akhir | Pilih: Shutdown, Restart, Sleep, Hibernate, Matikan layar saja. Default Shutdown. |
| F3 | Peringatan sebelum aksi | Notifikasi + jendela kecil 60 detik (dapat diatur) sebelum eksekusi, dengan tombol "Batalkan" dan "Tunda 15 menit". |
| F4 | System tray | Ikon tray menampilkan sisa waktu di tooltip. Menu klik kanan: mulai preset, batalkan, buka, keluar. |
| F5 | Jadwal harian | Matikan otomatis pada jam tertentu (mis. 23:30), pilih hari aktif. |
| F6 | Mode idle | Jika tidak ada input keyboard/mouse selama N menit, jalankan aksi akhir (dengan peringatan). |
| F7 | Mulai bersama Windows | Opsi autostart, berjalan minimal di tray. |
| F8 | Persistensi | Pengaturan dan timer aktif tersimpan; jika aplikasi dibuka ulang sebelum waktu habis, timer dilanjutkan. |

### 4.1b Simpan Pekerjaan Otomatis (Auto-Save sebelum mati)

Tujuan: pekerjaan yang belum sempat disimpan tidak hilang saat komputer dimatikan otomatis.

| ID | Fitur | Deskripsi |
|----|-------|-----------|
| F14 | Simpan sebelum aksi | Setelah masa peringatan habis dan sebelum shutdown/restart/sleep/hibernate, aplikasi mencoba menyimpan dokumen yang belum tersimpan di aplikasi yang terbuka. |
| F15 | File lama | Dokumen yang sudah punya nama dan lokasi disimpan di tempat asalnya (Ctrl+S), tidak membuat salinan baru. |
| F16 | File baru | Dokumen baru yang belum pernah disimpan (Untitled/Dokumen1) disimpan otomatis ke folder khusus di drive D, dengan struktur `D:\AutoSave\<tanggal_jam>\<NamaAplikasi>\`. Nama file dibuat otomatis dari judul jendela + waktu. |
| F17 | Laporan hasil | Setelah proses, tampilkan/catat daftar: apa yang disimpan, di mana, dan apa yang gagal. Dapat dibuka dari tray pada sesi berikutnya. |
| F18 | Kebijakan gagal | Pengaturan: jika ada yang gagal disimpan, (a) batalkan shutdown dan beri tahu, atau (b) lanjut shutdown. Default (a). |
| F19 | Daftar aplikasi | Pengguna memilih aplikasi mana yang disimpan (default: Notepad, Notepad++, Word, Excel, PowerPoint, VS Code). |

Aturan keselamatan:
- Tidak pernah menimpa file lama dengan isi yang tidak diketahui; Ctrl+S hanya dikirim ke jendela yang terdeteksi punya perubahan belum tersimpan.
- Folder AutoSave tidak otomatis dihapus; tidak ada pembersihan tanpa persetujuan.
- Aplikasi yang tidak didukung hanya dilaporkan ("tidak bisa disimpan otomatis"), tidak dipaksa.

Cakupan dukungan (realistis): tidak ada cara universal untuk menyimpan isi aplikasi lain. Strategi bertingkat:
1. Aplikasi Office (Word/Excel/PowerPoint): lewat COM Automation, `SaveAs` ke folder AutoSave untuk dokumen baru. Paling andal.
2. Aplikasi editor teks (Notepad, Notepad++, VS Code): lewat UI Automation / kirim Ctrl+S, lalu isi dialog Save As dengan path AutoSave untuk dokumen baru. VS Code dan Notepad++ punya hot-exit/session snapshot sendiri; aplikasi hanya memastikan itu aktif.
3. Aplikasi lain: deteksi tanda "belum tersimpan" di judul jendela (`*`, "Untitled"), coba Ctrl+S, bila muncul dialog Save As isi path AutoSave; bila gagal, laporkan.
4. Browser, game, dan aplikasi web: tidak didukung (tidak ada dokumen lokal).

### 4.2 Tambahan (v1.1)

| ID | Fitur | Deskripsi |
|----|-------|-----------|
| F9 | Hotkey global | Mis. Ctrl+Alt+S untuk mulai timer terakhir, Ctrl+Alt+C untuk batal. |
| F10 | Mode tunda saat media diputar | Opsi: jangan jalankan mode idle bila video/audio sedang diputar (pakai deteksi audio session), karena tontonan tidak dihitung idle namun tetap statis di layar. Opsi ini dapat dimatikan. |
| F11 | Matikan layar saat idle | Layar dimatikan lebih cepat (mis. 5 menit) terpisah dari shutdown (mis. 30 menit). |
| F12 | Riwayat | Log aksi terakhir (kapan, kenapa: timer/jadwal/idle/dibatalkan). |
| F13 | Tema | Terang/gelap/ikuti sistem. Default gelap (aman untuk layar). |

### 4.3 Ide jauh (backlog)

- Pixel shift / overlay penggeser kecil untuk mengurangi burn-in pada elemen statis (taskbar).
- Pengingat istirahat layar.

## 5. Alur Pengguna Utama

1. Pengguna membuka aplikasi (atau klik kanan tray), memilih "60 menit" + aksi "Shutdown", tekan Mulai.
2. Aplikasi minimize ke tray; tooltip menampilkan "Shutdown dalam 59:12".
3. 60 detik sebelum habis, muncul jendela peringatan dengan hitung mundur.
4. Pengguna tidak merespons, komputer shutdown. Atau pengguna menekan "Tunda 15 menit" / "Batalkan".

## 6. Persyaratan Fungsional

- FR1: Timer berbasis waktu absolut (jam akhir), bukan penghitung tick, agar akurat setelah sleep atau jam sistem berubah.
- FR2: Jika komputer resume dari sleep dan waktu akhir sudah lewat, jalankan aksi dengan peringatan singkat (10 detik), bukan langsung tanpa peringatan.
- FR3: Hanya satu instance aplikasi berjalan; membuka kedua kali memfokuskan instance pertama.
- FR4: Peringatan harus tampil di atas jendela lain (topmost) dan tidak bisa tersembunyi di balik aplikasi fullscreen sebisa mungkin; sertakan bunyi pendek.
- FR5: Opsi "Paksa tutup aplikasi" (force) untuk shutdown agar aplikasi yang menolak menutup tidak menggagalkan shutdown. Default aktif, dengan catatan risiko data belum tersimpan.
- FR6: Pembatalan harus selalu berhasil sampai detik terakhir pra-eksekusi.
- FR7: Validasi input: durasi minimal 1 menit, maksimal 24 jam.
- FR8: Idle diukur lewat `GetLastInputInfo`; pengukuran dikoreksi saat sesi terkunci.

## 7. Persyaratan Non-Fungsional

- Memori < 60 MB saat berjalan di tray; CPU ~0% saat idle.
- Ukuran installer < 30 MB.
- Mulai < 1 detik.
- Tidak butuh hak Administrator untuk operasi normal (shutdown/restart/sleep untuk pengguna biasa).
- Tidak mengirim data apa pun ke internet. Semua lokal.
- Mendukung Windows 10 22H2 dan Windows 11; DPI scaling 100–200%.
- Bahasa UI: Indonesia (default), Inggris (opsional).

## 8. Kriteria Keberhasilan

- Komputer mati dalam ±2 detik dari waktu yang dijadwalkan pada 20 uji berturut-turut.
- Tidak ada shutdown tanpa peringatan pada skenario normal.
- Pengguna dapat memulai timer dari tray dalam ≤ 2 klik.
- Dalam 30 hari pemakaian, tidak ada kejadian PC menyala semalaman tanpa disengaja.

## 9. Risiko dan Mitigasi

| Risiko | Mitigasi |
|--------|----------|
| Kehilangan data karena shutdown paksa | Peringatan 60 detik, tombol tunda, opsi force dapat dimatikan |
| Idle salah deteksi saat menonton film | F10 deteksi media; peringatan sebelum aksi |
| Aplikasi tidak berjalan setelah reboot | Autostart (F7), pengecekan saat startup |
| Antivirus menandai `shutdown.exe` | Pakai API Win32 (`ExitWindowsEx`) langsung, bukan memanggil proses |
| Sleep/resume membuat timer meleset | Waktu absolut (FR1, FR2) |
| Auto-save mengirim tombol ke jendela yang salah | Hanya targetkan proses di daftar aplikasi; verifikasi judul jendela sebelum kirim; batas waktu per aplikasi (10 dtk) |
| Dialog tak terduga (mis. "Simpan sebagai format lain") menghalangi | Batas waktu, lalu laporkan gagal; kebijakan F18 menentukan lanjut atau batal |
| Auto-save menimpa file | Hanya Ctrl+S pada file yang sudah bernama; file baru selalu nama unik berstempel waktu |
| Shutdown tertunda terlalu lama karena auto-save | Batas total 60 detik, lalu kebijakan gagal berlaku |

## 10. Keputusan Teknis

- Platform: .NET 8, WPF (UI) + `Hardcodet.NotifyIcon.Wpf` atau WinForms `NotifyIcon` untuk tray.
- Alasan: native Windows, ringan, API power/idle tersedia langsung lewat P/Invoke. Flutter/Electron dinilai berlebihan untuk utilitas tray kecil.
- Penyimpanan: JSON di `%APPDATA%\AutoShutdownTimer\settings.json`.
- Distribusi: installer MSIX atau Inno Setup, plus build portable single-file.

## 11. Pertanyaan Terbuka

1. Monitor hanya satu atau lebih? (Memengaruhi ide pixel shift di backlog.)
2. Apakah perlu aksi "matikan layar saja" sebagai default saat idle pendek?
3. Bahasa UI cukup Indonesia saja?
4. Aplikasi apa saja yang paling sering Anda pakai untuk bekerja (menentukan prioritas dukungan auto-save)?
5. Jika ada dokumen gagal disimpan, lebih baik shutdown dibatalkan atau tetap lanjut?
