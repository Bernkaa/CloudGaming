# Cara menerbitkan versi baru

1. Naikkan `Version` dan tambah catatan di `AppInfo.Notes` (file `Update.cs`).
2. Jalankan `./build.sh`. Hasilnya `build/CloudGaming-Setup-<versi>.exe` dan `build/sha256.txt`.
3. Di repo GitHub (default `Bernkaa/CloudGaming`), buat rilis baru:
   - Tag: `v<versi>`, misalnya `v2.2.0`
   - Lampirkan `CloudGaming-Setup-<versi>.exe` (nama file harus diawali `CloudGaming-Setup`)
   - Isi catatan rilis; baris `SHA-256: ...` dari `build/sha256.txt` boleh ditambahkan sebagai cadangan
   - Dengan GitHub CLI: `gh release create v2.2.0 build/CloudGaming-Setup-2.2.0.exe --title "Cloud Gaming 2.2.0" --notes-file notes.md`
4. Aplikasi yang terpasang akan menemukan versi baru dalam sehari, atau langsung lewat menu Pembaruan.

Repo harus publik. Untuk memakai repo lain, buat `%APPDATA%\CloudGaming\update.json` berisi `{"Repo":"pemilik/nama-repo"}`.
Pembaruan hanya dipasang jika hash SHA-256 file cocok dengan yang dicatat GitHub.
