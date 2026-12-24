# Wing C Level 3: catatan kerja

- Scene: `Assets/_Greenhouse/WingC_Nursery/Scenes/WingC_Level3.unity`, branch `wing-c-level3`.
- Kerja dilakukan di salinan project `D:\Project\WingC_BuildCopy` lewat Unity batch mode (jendela Unity asli ter-minimize), lalu hasilnya disalin ke sini.
- Jalankan alat: tulis nama menu ke `WingC_BuildCopy/Temp/wingc_run.txt`. Log: `WingC_BuildCopy/batch.log`. PID: `batch.pid`.
- Urutan menu `Chlorova > Wing C`: 1 Move Furniture, 2 Build New Objects, 3 Refresh Look and Light, 4 Build Interactions, 5 Link Voice Clips, Play Test, Take Photos.
- Batas: hanya WingC_Level3, folder WingC_Nursery, dan Docs. Commit lokal, tanpa push. Main scene dan file teman tidak diubah.

| Tahap | Status |
|---|---|
| Foto before | selesai |
| Geser barang, objek baru, tampilan, lighting | selesai |
| Task, 4 station, quiz, ending, sound | selesai, tes otomatis 56 dari 56 lolos |
| Salin ke project asli dan commit | selesai (lokal, belum push) |
| Narasi Aria, tes di headset | belum, bagian pemilik project |

## Scene split for GitHub (24 Dec 2026)

The meshes that were saved inside `WingC_Level3.unity` now live in `Models/SceneMeshes/` (3 files, each about 50 MB or less). The scene went from 128 MB to 9.6 MB and no longer needs Git LFS. After rebuilding the scene, run `Chlorova > Wing C > 6 Move Scene Meshes To Files` before committing. Checked: all objects identical before and after, play test 56/56.
