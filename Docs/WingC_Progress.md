# Wing C Level 3: catatan kerja

- Scene: `Assets/_Greenhouse/WingC_Nursery/Scenes/WingC_Level3.unity`, branch `wing-c-level3`.
- Kerja dilakukan di salinan project `D:\Project\WingC_BuildCopy` lewat Unity batch mode (jendela Unity asli ter-minimize), lalu hasilnya disalin ke sini.
- Jalankan alat: tulis nama menu ke `WingC_BuildCopy/Temp/wingc_run.txt`. Log: `WingC_BuildCopy/batch.log`. PID: `batch.pid`.
- Script menu 1 sampai 12 dan Create Level 3 Scene, plus Take Photos dan Write Object List, dihapus dari project pada 30 Des 2026, karena hasilnya sudah ada di scene. Versi terakhirnya ada di commit `fec6106`.
- Urutan menu `Chlorova > Wing C` (dulu): 1 Move Furniture, 2 Build New Objects, 3 Refresh Look and Light, 4 Build Interactions, 5 Link Voice Clips, Play Test, Take Photos.
- Batas: hanya WingC_Level3, folder WingC_Nursery, dan Docs. Commit lokal, tanpa push. Main scene dan file teman tidak diubah.

| Tahap | Status |
|---|---|
| Foto before | selesai |
| Geser barang, objek baru, tampilan, lighting | selesai |
| Task, 4 station, quiz, ending, sound | selesai, tes otomatis 56 dari 56 lolos |
| Salin ke project asli dan commit | selesai (lokal, belum push) |
| Narasi Aria (79 mp3, `Audio/Voice`, suara en-US-AriaNeural): cerita dan task terpisah, suara berhenti begitu kejadiannya lewat | terpasang 25 Des 2026, belum dimainkan. Cek cepat: menu Play Test Voice |
| Tes di headset | belum, bagian pemilik project |

## Scene split for GitHub (24 Dec 2026)

The meshes that were saved inside `WingC_Level3.unity` now live in `Models/SceneMeshes/` (3 files, each about 50 MB or less). The scene went from 128 MB to 9.6 MB and no longer needs Git LFS. After rebuilding the scene, run `Chlorova > Wing C > 6 Move Scene Meshes To Files` before committing. Checked: all objects identical before and after, play test 56/56.

## Babak 2, UI baru, pembuka (25 Des 2026)

Alat baru: `9 Build Part 2` (aman diulang, ikut memasang UI), `10 Build Entrance`, `11 Apply Sage UI`, `Play Test Part 2`, `Play Test Start`, `Play Test Stars`, `Play Test Screens` (teks task dan outline di semua station, sekitar 15 detik), `Play Test Drawers`. `12 Fix Double Pots And Floor Gaps` (aman diulang). Menu 1 sampai 4 jangan dijalankan ulang.

| Bagian | Status |
|---|---|
| Quiz 1 menutup Babak 1, quiz 2 di belakang tangki menutup Babak 2; total 13 tugas | terpasang, tes otomatis lolos |
| 4 tugas baru: udara, pindah bibit, dokter tanaman, pesanan di troli | terpasang, tes otomatis lolos |
| UI Sage Greenhouse (`UI/Sage`, `BuildNurserySage.cs`): papan, quiz, teks, alat ukur, bintang, cincin, panah pemandu | terpasang, tes otomatis lolos |
| Langkah kaki (`NurseryFootsteps.cs`, `Audio/Footsteps`) | terpasang, tes otomatis lolos |
| Kedip: pindai ulang seluruh wing, tidak ada lagi permukaan yang berkedip | selesai |
| Mulai dari hub tanpa petunjuk apa pun (`NurseryEntrance.cs`), petunjuk Wing C baru muncul di pintunya | terpasang, lihat 27 Des 2026 |
| Teks di layar: task di atas (`NurserySteps.cs`), narasi di bawah dalam tanda kutip (`NurseryHud.cs`). Di headset jadi panel yang mengikuti kepala | terpasang, Play Test Screens 58 dari 58, belum dicoba di headset |
| Outline menyala pada barang yang dipakai, semua pilihan ikut menyala (`NurseryOutline.cs`, `Shaders/NurseryOutline*.shader`) | terpasang, sudah dilihat di semua station |
| Font narasi italic, sekop harus ditahan 0,6 detik, suhu dan kelembapan tampil di layar saat task udara | terpasang, menunggu dimainkan pemilik project |
| Panah pemandu rebah datar, lampu pasien "Dark" dinaikkan di atas tanaman | terpasang, tes lolos |
| Meja tanah digeser 70 cm menjauh dari tangki; troli diturunkan ke lantai | terpasang |
| Tes otomatis penuh | 142 dari 142 lolos, 0 error Console |
| Tes main penuh, narasi (51 kalimat), tes di headset | belum, bagian pemilik project |

Foto dan catatan paper ada di `B:\unityprojects\Paper_WingC`, sengaja di luar repo. Play Test menimpa foto di `Paper_WingC\Foto\05_Tahap_Main`.
Hub: posisi `Hub.prefab` di main scene (0,095, -0,1, -0,044), Wing C di (0, 0, -16), sama dengan `WingC_Level3`. Jadi salinan hub pas di tempatnya, dan `_Shared` cuma dibaca.
Sebelum Play Test, cek RAM bebas dan tutup program berat lain (Unreal, OBS).

## 25 Des 2026: cutscene dihapus

Pembuka dengan kamera otomatis dihapus atas permintaan. Pemain mulai di hub, bisa langsung jalan, dan memilih wing sendiri (`NurseryEntrance.cs`, menu `10 Build Entrance`). Bintang yang dulu memandu dari hub ke pintu dihapus 27 Des 2026. Hub di scene ini hanya salinan dan diberi pagar tak terlihat. Bintang station 1 dipindah ke tengah lemari. Posisi bintang di station lain belum dicek.

## Headset (25 Des 2026)

- Teks di headset menempel ke pandangan (`NurseryHud.Hold`), lebar 3,2 m pada jarak 1,5 m: task sekitar 55% lebar pandangan, seperti di laptop.
- Ambil dan tekan memakai telunjuk (trigger); grip juga tetap bisa (`NurseryComfort.IndexFinger`).
- Laci: di headset badan pemain tidak lagi terdorong oleh penghalang di depan laci (`NurseryDrawer.LetPlayerLean`).
- Kalau Link putus saat main, Play harus dihentikan dan dimulai lagi.
- `NurseryComfort.cs`: stick kanan berputar halus (75 derajat per detik), dan pemain yang duduk dinaikkan sampai tinggi mata 1,6 m. Hanya aktif di headset. Belum dicoba dengan headset terpasang di kepala.
- Lingkaran lantai: shader `Nursery/Ring`, digambar di atas lantai dan perabot, berputar, tanpa collider, lebar 0,84 m.
- Untuk memakai headset: Meta Horizon Link harus jadi runtime OpenXR aktif, dan Mouse Mode dimatikan.
- Pot yang dilepas di depan alasnya (terlihat pas dari mata pemain, tapi masih setengah meter di depan) sekarang masuk ke alas itu (`NurseryOrder.Meant`). Berlaku juga untuk pesanan di troli. Tes: menu `Play Test Pots and Boards`, 24 lulus.
- Benar dan salah di alas sekarang berwarna sama di semua alas.
- Papan quiz: "Correct!" memakai pelat hijau bercentang; layar akhir menampilkan centang per soal dan skor.
- Teks di headset diturunkan 20 cm (`NurseryHud.Drop`).
- Lighting Level 3 (matahari, ambient, kabut, langit) realtime dan tersimpan di `WingC_Level3`. Ambient, kabut, dan langit adalah milik scene, jadi harus diatur lagi saat Level 3 dipasang ke main scene.

## 27 Des 2026: cek glitch, benda tertimpa, dan celah

Dipasang di main scene dan `WingC_Level3` (`NurseryTidy.cs`, menu 12):

- 17 pot hias berisi dua pot yang saling menembus: sekarang satu. Penyebabnya sudah dibetulkan di `BuildNurseryLook.Pots`.
- Meja, rak, papan, peti, ember, dan keset mengambang 1 sampai 5 cm: sekarang menyentuh lantai. Tinggi permukaan meja tidak berubah.
- Laci benih: isi laci sampai ke belakang, tidak ada celah lagi (`NurseryDrawer.BedBack`).
- Tiang sudut dekat Wing B berkedip karena dua tiang menempati tempat yang sama: tiang Wing C dibuat 3 mm lebih besar.
- Gembor kuning menggantung di luar rak: digeser masuk, dua botol semprot pindah ke rak bawah.
- Bintang station 1 menutupi tulisan "Drawer A": dinaikkan 9 cm.

Tes: Play Test penuh 179 dari 180. Satu yang gagal (sudut belakang laci A dengan Mouse Mode) sudah ada sebelum perubahan ini. Belum dilihat di headset.

## 27 Des 2026: tidak ada panah dari hub ke Wing C

Pemain bebas memilih Wing A, B, atau C, jadi di hub tidak ada panah, bintang, cincin, teks, garis kuning, atau suara dari Wing C. Semuanya bergantung pada satu tanda, `NurseryHud.Here`: menyala di pintu Wing C, mati lagi kalau pemain keluar. Bintang membesar pelan, tidak muncul tiba-tiba. Kalimat `Do_Enter` tidak dipakai lagi.

Di main scene, `WingGate` (buatan tim) menutup pintu di belakang pemain sampai tugas wing itu selesai.
