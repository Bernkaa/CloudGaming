# Cloud Gaming

Aplikasi Windows untuk bermain game di PC sendiri dari jarak jauh. Streaming memakai Sunshine dan Moonlight, jaringan memakai Tailscale.

- `App.cs`: layar pilih peran dan titik masuk
- `Common.cs`: tampilan dan fungsi bersama
- `Host.cs`: penyiapan host, pairing, daftar game (API lokal Sunshine)
- `Client.cs`: pairing, main, pengaturan, cek lag (perintah Moonlight)
- `Update.cs`: versi, catatan rilis, dan pembaruan dari GitHub Releases
- `FKeys.cs`: Caps Lock + angka menjadi F1-F12 saat bermain
- `installer.nsi`: installer

Build di Linux (Ubuntu): `apt install mono-devel nsis binutils-mingw-w64-x86-64 gcc`, lalu `./build.sh`.
Hasil ada di `build/`.

Syarat: Windows 10/11 64-bit (x64 atau ARM64) untuk bermain. Host: Windows 11 x64; Windows 10 dan ARM64 tidak didukung resmi atau masih eksperimental.
Menerbitkan versi baru: lihat `RELEASE.md`.

Lisensi: MIT, lihat `LICENSE`. Sunshine dan Moonlight (GPL-3.0), Tailscale, dan ViGEmBus tidak disertakan; semuanya dipasang terpisah dari sumber resminya.
