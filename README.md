# Auto Shutdown Timer

Utilitas Windows untuk mematikan komputer otomatis (timer, jadwal harian, idle) agar monitor tidak terkena burn-in. Menyimpan pekerjaan yang belum tersimpan sebelum mati.

Dokumen: [PRD](PRD.md) · [TASK](TASK.md) · [DESIGN](DESIGN.md) · [prototype GUI](gui-prototype.html)

## Build

Butuh .NET 8 SDK, Windows 10/11.

```
dotnet build
dotnet test
dotnet run --project src/AutoShutdownTimer.App
```
