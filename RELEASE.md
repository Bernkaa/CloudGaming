# Cara menerbitkan versi baru

1. Naikkan `Version` dan tambah catatan di `AppInfo.Notes` (file `Update.cs`).
2. (Opsional) Uji build lokal dengan `./build.sh`.
3. Tulis catatan rilis di `release-notes/notes-<versi>.md` (tanpa baris SHA-256; itu ditambahkan otomatis).
4. Commit, lalu buat dan kirim tag: `git tag v<versi> && git push origin main v<versi>`.
5. GitHub Actions (`.github/workflows/release.yml`) membangun installer, memastikan tag sama dengan versi di `Update.cs`, lalu menerbitkan rilis berisi `CloudGaming-Setup-<versi>.exe` dan catatannya.
6. Aplikasi yang terpasang akan menemukan versi baru dalam sehari, atau langsung lewat menu Pembaruan.

Repo harus publik. Untuk memakai repo lain, buat `%APPDATA%\CloudGaming\update.json` berisi `{"Repo":"pemilik/nama-repo"}`.
Pembaruan hanya dipasang jika hash SHA-256 file cocok dengan yang dicatat GitHub.
