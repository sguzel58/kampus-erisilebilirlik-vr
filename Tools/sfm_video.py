"""Video karelerinden COLMAP SfM (CPU). Brush / 3DGS eğitimi için COLMAP klasör düzeni üretir.

Kullanım:  python Tools/sfm_video.py Survey/Okul/Rampa [--exhaustive] [--max-size 1024]
Girdi: <kök>/images/*.jpg   Çıktı: <kök>/sparse/0 (cameras/images/points3D.bin), <kök>/database.db
Tek telefon kamerası varsayılır (SINGLE kamera, OPENCV modeli). Ardışık eşleme (overlap 12)
ve isteğe bağlı tam eşleme kullanılır. En çok kayıtlı görüntüye sahip model sparse/0 olur.
"""
import argparse, shutil, time
from pathlib import Path
import pycolmap as pc

ap = argparse.ArgumentParser()
ap.add_argument("root", type=Path)
ap.add_argument("--exhaustive", action="store_true")
ap.add_argument("--overlap", type=int, default=12)
ap.add_argument("--max-size", type=int, default=1600)
a = ap.parse_args()
root, images = a.root, a.root / "images"
db = root / "database.db"
if db.exists(): db.unlink()
work = root / "sparse_all"
shutil.rmtree(work, ignore_errors=True); work.mkdir(parents=True)
t0 = time.time()

reader = pc.ImageReaderOptions(); reader.camera_model = "OPENCV"
ext = pc.FeatureExtractionOptions()
ext.max_image_size = a.max_size
ext.use_gpu = False
ext.sift.max_num_features = 8192
pc.extract_features(db, images, camera_mode=pc.CameraMode.SINGLE, reader_options=reader,
                    extraction_options=ext, device=pc.Device.cpu)
print(f"özellik çıkarımı {time.time()-t0:.0f} sn")
if a.exhaustive:
    pc.match_exhaustive(db, device=pc.Device.cpu)
else:
    pair = pc.SequentialPairingOptions(); pair.overlap = a.overlap; pair.quadratic_overlap = True
    pc.match_sequential(db, pairing_options=pair, device=pc.Device.cpu)
print(f"eşleme {time.time()-t0:.0f} sn")
opts = pc.IncrementalPipelineOptions()
maps = pc.incremental_mapping(db, images, work, options=opts)
if not maps: raise SystemExit("Rekonstrüksiyon yok")
best = max(maps, key=lambda i: maps[i].num_reg_images())
rec = maps[best]
n = len(list(images.glob("*.jpg")))
print(f"model {best}: {rec.num_reg_images()}/{n} kare kayıtlı, {rec.num_points3D()} nokta, "
      f"ort. yeniden izdüşüm hatası {rec.compute_mean_reprojection_error():.3f} px, toplam {time.time()-t0:.0f} sn")
for i, m in maps.items(): print("  parça", i, m.num_reg_images(), "kare")
out = root / "sparse" / "0"
shutil.rmtree(root / "sparse", ignore_errors=True); out.mkdir(parents=True)
rec.write(out)
