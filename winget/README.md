# Menerbitkan di winget

Berkas pengajuan ada di `manifests/b/Bernka/CloudGaming/<versi>`. Workflow **Uji winget** memeriksanya, memasang installernya secara senyap, lalu menghapusnya lewat winget.

## Pengajuan pertama

Di PC Windows, buka PowerShell:

```powershell
winget install Microsoft.WingetCreate
Invoke-WebRequest https://github.com/Bernkaa/CloudGaming/archive/refs/heads/main.zip -OutFile "$env:TEMP\cg.zip"
Expand-Archive "$env:TEMP\cg.zip" "$env:TEMP\cg" -Force
wingetcreate submit "$env:TEMP\cg\CloudGaming-main\winget\manifests\b\Bernka\CloudGaming\2.4.0"
```

Browser terbuka untuk masuk ke GitHub. Setelah itu pull request dibuat otomatis di `microsoft/winget-pkgs`. Bila bot Microsoft meminta persetujuan CLA, baca isinya dan balas di pull request sesuai petunjuknya.

## Yang mungkin menghambat

Installer memakai sertifikat Bernka buatan sendiri, sehingga Windows SmartScreen menganggapnya belum dikenal. Pada uji kami, `winget install --manifest` berhenti menunggu jawaban di jendela SmartScreen. Kalau pemeriksaan Microsoft gagal karena hal ini, tandatangani installer dengan sertifikat dari lembaga yang dipercaya Windows, terbitkan versi baru, lalu ajukan versi itu. Pilihan berbayarnya antara lain Certum Open Source Code Signing. SignPath Foundation gratis, tetapi menilai reputasi proyek dan sudah menolak Bernka PC Utility pada Desember 2026 karena masih baru, jadi tunggu sampai penggunanya bertambah.

## Versi berikutnya

Setelah rilis GitHub terbit dan installernya terlampir:

```powershell
wingetcreate update Bernka.CloudGaming --version 2.5.0 --urls https://github.com/Bernkaa/CloudGaming/releases/download/v2.5.0/CloudGaming-Setup-2.5.0.exe --submit
```

Workflow rilis menyimpan satu versi sebelumnya, supaya pemasangan lewat winget tetap jalan sampai versi baru disetujui. Jangan terbitkan dua versi berturut-turut sebelum winget diperbarui, dan jangan mengganti file installer yang sudah diajukan karena hash-nya harus tetap sama.
