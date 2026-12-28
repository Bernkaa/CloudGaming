# Kebijakan privasi

Berlaku untuk **Cloud Gaming** (edisi GitHub) dan **Bernka Cloud Gaming** (edisi Microsoft Store), buatan Alvian William Yudhistira. Terakhir diubah: 28 Desember 2026. *[English below](#privacy-policy)*

**Singkatnya:** aplikasi ini tidak punya akun, iklan, atau pelacakan. Pembuatnya tidak menerima data apa pun dari aplikasi ini.

## Yang disimpan di PC Anda

| Data | Untuk apa |
| --- | --- |
| Alamat host, alamat MAC host (bila diisi), daftar nama game, dan pengaturan gambar | Menghubungkan ke PC host dan mengingat pilihan Anda |
| Hanya di edisi GitHub, peran Host: nama pengguna dan kata sandi Sunshine (dienkripsi Windows untuk akun Anda), serta riwayat perangkat yang terhubung | Mengatur Sunshine dan menampilkan riwayat |

Edisi GitHub menyimpannya di `%APPDATA%\CloudGaming` sampai Anda menghapusnya. Edisi Microsoft Store menyimpannya di folder paketnya sendiri, dan Windows menghapusnya saat aplikasi dihapus.

## Yang tersambung ke jaringan

| Tujuan | Kapan | Yang dikirim |
| --- | --- | --- |
| PC host milik Anda | Saat menghubungkan, mengecek lag, menyalakan host, dan bermain | PIN pairing serta input keyboard, mouse, dan controller, lewat Moonlight |
| Tailscale | Hanya bila Anda memakainya | Diatur [kebijakan privasi Tailscale](https://tailscale.com/privacy-policy) |
| GitHub, hanya edisi GitHub | Memeriksa dan mengunduh pembaruan | Permintaan versi terbaru |
| Server gambar Steam, hanya edisi GitHub peran Host | Saat Anda menambahkan game Steam | Nomor game, untuk mengambil gambar sampul |

Gambar, suara, dan input game mengalir di antara kedua komputer Anda, dan tidak melewati server pembuat aplikasi ini. Seperti situs web lain, layanan di atas melihat alamat internet (IP) Anda. Pembaruan edisi Store datang dari Microsoft Store, yang punya [kebijakan privasinya sendiri](https://privacy.microsoft.com/privacystatement).

Moonlight, Sunshine, dan Tailscale adalah program terpisah dengan aturan masing-masing.

## Halaman tes tombol dan laporan masalah

Halaman Tombol F1-F12 dan Controller menampilkan tombol yang ditekan selama halaman itu terbuka. Tombol itu tidak disimpan atau dikirim.

Laporan masalah hanya dibuat bila Anda mengklik tombolnya. Hasilnya file ZIP di Desktop yang tidak dikirim ke mana pun. Isinya versi aplikasi dan Windows, nama komputer, status komponen, controller yang terdeteksi, dan alamat host. Di peran Host (edisi GitHub) isinya termasuk log Sunshine. Baca dulu sebelum membagikannya.

## Pertanyaan

[Buat issue di GitHub](https://github.com/Bernkaa/CloudGaming/issues). Jangan menulis hal rahasia di sana, karena semua orang bisa membacanya.

---

# Privacy policy

For **Cloud Gaming** (GitHub edition) and **Bernka Cloud Gaming** (Microsoft Store edition) by Alvian William Yudhistira. Last changed: 28 December 2026.

**In short:** the app has no account, no ads, and no tracking. Its maker receives no data from the app.

## What is kept on your PC

| Data | Purpose |
| --- | --- |
| Host address, host MAC address (if entered), list of game names, and picture settings | Connecting to your host PC and remembering your choices |
| GitHub edition, Host role only: Sunshine username and password (encrypted by Windows for your account), and a history of connected devices | Managing Sunshine and showing the history |

The GitHub edition keeps this in `%APPDATA%\CloudGaming` until you delete it. The Microsoft Store edition keeps it in its own package folder, and Windows deletes it when the app is removed.

## What connects to a network

| Destination | When | What is sent |
| --- | --- | --- |
| Your own host PC | Pairing, checking lag, waking the host, and playing | Pairing PIN and keyboard, mouse, and controller input, through Moonlight |
| Tailscale | Only if you use it | Covered by the [Tailscale privacy policy](https://tailscale.com/privacy-policy) |
| GitHub, GitHub edition only | Checking for and downloading updates | A request for the latest version |
| Steam image server, GitHub edition Host role only | When you add a Steam game | The game number, to fetch cover art |

Game video, sound, and input travel between your two computers and do not pass through any server run by the maker of this app. Like any website, the services above see your internet (IP) address. Updates for the Store edition come from the Microsoft Store, which has [its own privacy statement](https://privacy.microsoft.com/privacystatement).

Moonlight, Sunshine, and Tailscale are separate programs with their own terms.

## Key test pages and problem reports

The F1-F12 and Controller pages show the keys and buttons you press while that page is open. They are not saved or sent.

A problem report is made only when you click its button. It is a ZIP file on your Desktop and is not sent anywhere. It holds the app and Windows versions, computer name, component status, detected controllers, and host address. In the Host role (GitHub edition) it also includes Sunshine logs. Read it before sharing it.

## Questions

[Open an issue on GitHub](https://github.com/Bernkaa/CloudGaming/issues). Do not post anything secret there, because everyone can read it.
