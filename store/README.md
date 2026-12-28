# Menerbitkan di Microsoft Store

Jalurnya MSIX, sama seperti Bernka PC Utility: tidak perlu membeli sertifikat, karena Microsoft yang menandatangani paket setelah lolos pemeriksaan.

## Isi edisi Store

Edisi Store hanya berisi peran **Bermain**. Peran **Host** tetap di edisi GitHub, karena butuh hak administrator, layanan Sunshine, dan driver ViGEmBus.

| Hal | Edisi GitHub | Edisi Store |
| --- | --- | --- |
| Peran | Host dan Bermain | Bermain |
| Penyiapan host | Di dalam aplikasi | Halaman **PC host** mengarahkan ke installer edisi GitHub lewat browser |
| Pembaruan | Dari GitHub, di dalam aplikasi | Dari Microsoft Store |
| Moonlight dan Tailscale | Dipasang lewat winget | Tombol membuka situs resminya |
| Tailscale | Aktif sejak awal | Opsional: mulai dengan "Jaringan rumah saja" |

## Langkah

- [ ] 1. Partner Center: buat produk baru jenis **MSIX or PWA app**, pesan nama `Bernka Cloud Gaming`.
- [ ] 2. Buka Product identity. Cocokkan dengan `store/identitas.json`. `publisher` dan `publisherDisplayName` sudah sama dengan Bernka PC Utility; `name` masih perkiraan dan harus disamakan.
- [ ] 3. Bila ada yang berbeda, ubah `store/identitas.json`, lalu tunggu workflow **Paket Microsoft Store** hijau.
- [ ] 4. Unduh artifact `store-windows-2025`: berisi `.msix` dan folder `gambar`.
- [ ] 5. Isi bahan di bawah, unggah paket dan gambar, lalu kirim.

Untuk pembaruan berikutnya, versi di paket harus lebih tinggi. Naikkan `Version` di `Update.cs`.

## Isian Partner Center

| Isian | Nilai |
| --- | --- |
| Category | Games. Aturan Store 10.1.1 menggolongkan aplikasi main game jarak jauh sebagai game |
| Price | Free |
| Device family | Windows 10/11 Desktop |
| Language | Indonesian. Tampilan aplikasinya hanya berbahasa Indonesia |
| Privacy policy URL | `https://github.com/Bernkaa/CloudGaming/blob/main/PRIVACY.md` |
| Website | `https://github.com/Bernkaa/CloudGaming` |
| Support | `https://github.com/Bernkaa/CloudGaming/issues` |
| Logo | `store/logo-300.png` |

Kuesioner usia (IARC): aplikasi ini tidak memuat game, iklan, pembelian, obrolan, atau pembagian lokasi. Jawab sesuai pertanyaan yang muncul.

### Deskripsi

Kalimat pertama wajib tetap di awal: aturan 10.2.4 meminta ketergantungan pada program lain disebut di awal deskripsi.

Aplikasi ini memerlukan program lain yang dipasang terpisah: Moonlight di PC ini, dan Sunshine di PC lain milik Anda tempat game berjalan (PC host). Untuk bermain dari luar rumah, kedua PC juga perlu Tailscale.

Bernka Cloud Gaming membantu Anda memainkan game dari PC sendiri di laptop lain. Game berjalan di PC host, gambarnya tampil di laptop, dan keyboard, mouse, serta controller laptop mengendalikannya.

- Hubungkan ke PC host dengan PIN, lalu pilih game dari daftar
- Atur resolusi, FPS, bitrate, dan codec, berbeda untuk setiap game
- Profil Kompetitif untuk mengutamakan respons cepat
- Cek lag ke host dan lihat apakah koneksinya langsung atau lewat relay
- Tes tombol F1-F12 dan controller sebelum bermain
- Nyalakan PC host dari jauh dengan Wake-on-LAN, bila PC dan jaringannya mendukung
- Panduan penyiapan langkah demi langkah, termasuk untuk PC host

Aplikasi ini tidak menyediakan game, langganan, atau server. Anda memakai PC dan game milik sendiri. Lag bergantung pada jaringan Anda.

Gratis, tanpa iklan, tanpa akun, dan kodenya terbuka dengan lisensi MIT. Moonlight, Sunshine, dan Tailscale dibuat oleh pihak lain dan tidak berafiliasi dengan aplikasi ini.

### Alasan izin runFullTrust (restricted capability)

This is a classic .NET Framework desktop (Windows Forms) app packaged as MSIX, so it needs runFullTrust to run at all. It uses it to start the user's own copy of Moonlight with the chosen picture settings, read the status of Tailscale if installed, and read keyboard and controller input on the app's test pages. It does not request elevation (no allowElevation), and it installs no drivers, services, or other software.

### Notes for certification

The user interface is in Indonesian. No account or sign-in is needed.

WHAT IT IS: a launcher and settings companion for the Moonlight client. It plays games from the user's own second PC. It includes no games, no subscription, and no server.

DEPENDENCIES (also disclosed at the start of the description):
- Moonlight (moonlight-stream.org), required on this PC. An ordinary app, with no driver or NT service.
- Sunshine, on the other PC (the host).
- Tailscale, optional, only for playing over the internet. It is off by default ("Jaringan rumah saja" is checked).
The app does not download or install any of these. Its buttons open the official websites.

HOST SETUP PAGE: the "PC host" page has a button that opens, in the default browser, the installer of our own open-source full edition, which sets up the host PC. The user downloads and runs it themselves, usually on another PC. It is optional: a host that already runs Sunshine works without it. The Store app is not updated or changed by it.

TEST WITHOUT A HOST PC:
1. Open the app. The setup guide (Panduan) appears.
2. Komponen: shows whether Moonlight and Tailscale are installed. "Siapkan laptop ini" opens the official Moonlight website if it is missing.
3. Gambar dan kontrol: change resolution, FPS, and bitrate.
4. Tombol F1-F12: press F1 to F12 and see the tiles light up. Keys are not stored.
5. Controller: connect a controller and press its buttons.
6. Main: type 127.0.0.1 as the host address (Alamat host). Cek lag: click "Mulai cek" to measure the round trip.

FULL TEST WITH A HOST PC on the same network:
1. Host: install Sunshine from https://github.com/LizardByte/Sunshine/releases and create its login.
2. This PC: install Moonlight from https://moonlight-stream.org.
3. Main: enter the host's IP address and click "Hubungkan". A 4-digit PIN appears. Enter it on the PIN page of Sunshine's web interface on the host.
4. Pick "Desktop" from the list and click "Main". Leave the stream with Ctrl+Alt+Shift+Q.

Updates come only from the Store. This edition has no updater of its own. Source: https://github.com/Bernkaa/CloudGaming
