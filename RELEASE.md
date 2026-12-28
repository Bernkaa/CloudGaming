# Cara menerbitkan versi baru

1. Naikkan `Version` dan tambah catatan di `AppInfo.Notes` (file `Update.cs`).
2. (Opsional) Uji build lokal dengan `./build.sh`.
3. Tulis catatan rilis di `release-notes/notes-<versi>.md`, lalu commit dan push ke `main`.
4. Pemilik repo menerbitkan rilis di GitHub: **Releases > Draft a new release**, tag `v<versi>` (target `main`), judul `Cloud Gaming <versi>`, lalu **Publish release**. Deskripsi boleh dikosongkan.
5. GitHub Actions (`.github/workflows/release.yml`) memastikan tag sama dengan versi di `Update.cs`, membangun installer, melampirkan `CloudGaming-Setup-<versi>.exe`, dan menambahkan catatan serta hash SHA-256 ke rilis. Tunggu sampai lambang centang hijau muncul di tab Actions (sekitar 3 menit).
6. Setelah installer terlampir, workflow menghapus rilis lama dan menyisakan satu versi sebelumnya, karena winget masih menunjuk ke sana. Tag versi lama tetap ada.
7. Ajukan versi baru ke winget. Caranya ada di [winget/README.md](winget/README.md).
7. Aplikasi yang terpasang akan menemukan versi baru dalam sehari, atau langsung lewat menu Pembaruan.

Repo harus publik. Untuk memakai repo lain, buat `%APPDATA%\CloudGaming\update.json` berisi `{"Repo":"pemilik/nama-repo"}`.
Pembaruan hanya dipasang jika hash SHA-256 file cocok dengan yang dicatat GitHub.

## Tanda tangan digital "Bernka"

Installer ditandatangani otomatis oleh workflow bila dua secret ini ada di repo (**Settings > Secrets and variables > Actions > New repository secret**):
- `SIGN_PFX_BASE64`: isi file `SIGN_PFX_BASE64.txt`
- `SIGN_PASS`: kata sandi .pfx

Sertifikatnya buatan sendiri (CN=Bernka, berlaku sampai Desember 2031). File `.pfx` dan kata sandinya adalah kunci rahasia: jangan di-commit ke repo dan jangan dibagikan. Bagian publiknya ada di `Bernka.cer`.
Tanpa secret ini, installer tetap dibuat, hanya tanpa tanda tangan.
