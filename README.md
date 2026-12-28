# Cloud Gaming

Mainkan game di PC sendiri dari laptop lain, dari mana saja. Satu aplikasi Windows untuk dua peran: **host** (PC tempat game berjalan) dan **bermain** (laptop yang Anda pegang). Streaming memakai Sunshine dan Moonlight; jaringan memakai Tailscale atau Wi-Fi rumah.

## Unduh

**[⬇ Unduh CloudGaming-Setup.exe (versi terbaru)](https://github.com/Bernkaa/CloudGaming/releases/latest/download/CloudGaming-Setup.exe)**

Catatan rilis semua versi ada di [halaman Releases](https://github.com/Bernkaa/CloudGaming/releases).

Butuh Windows 10 atau 11 versi 64-bit. Untuk peran host disarankan Windows 11 dengan kartu grafis Nvidia, AMD, atau Intel.

## Cara memasang

1. Unduh dan jalankan `CloudGaming-Setup.exe`. Kalau muncul **"Windows protected your PC"**, klik **More info** lalu **Run anyway**. Installer ditandatangani dengan nama **Bernka**, tetapi memakai sertifikat buatan sendiri, jadi Windows belum mengenalnya (lihat [Tanda tangan digital](#tanda-tangan-digital)).
2. Pasang aplikasi yang sama di PC host dan di laptop bermain.
3. Di PC host pilih **Jadikan host**; di laptop pilih **Bermain**.
4. Ikuti menu **Panduan** di masing-masing komputer. Titik hijau berarti langkah sudah beres.

Pembaruan berikutnya bisa dipasang dari menu **Pembaruan** di aplikasi.

## Fitur

- Penyiapan otomatis Sunshine, Moonlight, dan Tailscale; atau mode jaringan rumah tanpa Tailscale
- Pairing dengan PIN, daftar game dari Steam (dengan sampul) atau file .exe
- Profil kualitas per game, cek lag, tawaran sambung ulang saat terputus
- Tes tombol F1-F12 dan controller; Caps Lock + angka sebagai pengganti F1-F12
- Host: diagnosis dari log Sunshine, pilihan monitor, status driver controller, riwayat sesi, notifikasi, ikon tray
- Wake-on-LAN dan laporan masalah sekali klik

## Tanda tangan digital

Mulai versi 2.3.1, `CloudGaming.exe` dan installer ditandatangani dengan sertifikat **Bernka** buatan sendiri (bukan dari lembaga sertifikat). Artinya:

- Di **klik kanan > Properties > Digital Signatures** tertulis **Bernka**.
- Windows tetap menampilkan peringatan dan menyebut sertifikatnya tidak dipercaya, kecuali sertifikat `Bernka.cer` dipasang di komputer itu.

Sidik jari SHA-256 sertifikat yang asli:
`D5:53:F7:F6:27:F9:D7:76:C4:42:87:39:A8:3B:67:40:91:33:4D:33:1D:9B:AA:1A:3B:17:15:4A:89:3D:C5:42`

Untuk mempercayainya di komputer milik Anda sendiri, jalankan `Percayai-Bernka.ps1` sebagai Administrator. Pasang hanya kalau Anda mempercayai pemilik repo ini: komputer itu akan menerima program apa pun yang ditandatangani kunci Bernka.

## Untuk pengembang

- `App.cs`: layar pilih peran dan titik masuk
- `Common.cs`: tampilan dan fungsi bersama
- `Host.cs`, `Client.cs`: kedua peran
- `Features.cs`: log Sunshine, riwayat, Wake-on-LAN, controller, laporan
- `FKeys.cs`: Caps Lock + angka menjadi F1-F12 saat bermain
- `Update.cs`: versi, catatan rilis, dan pembaruan dari GitHub Releases
- `installer.nsi`: installer

Build di Linux (Ubuntu): `apt install mono-complete nsis binutils-mingw-w64-x86-64 gcc`, lalu `./build.sh`. Menerbitkan versi baru: lihat `RELEASE.md`.

## Lisensi

MIT, lihat `LICENSE`. Sunshine dan Moonlight (GPL-3.0), Tailscale, dan ViGEmBus tidak disertakan; semuanya dipasang terpisah dari sumber resminya.

## Edisi Microsoft Store

Edisi Store berisi peran Bermain saja dan diperbarui oleh Microsoft Store. Cara membuat dan mengirimnya ada di [store/README.md](store/README.md). Data yang dipakai aplikasi dijelaskan di [kebijakan privasi](PRIVACY.md).
