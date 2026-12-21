"""Bir video karesinde seçilen pikselin 3B konumunu (Unity koordinatı, metre) verir: ölçüm noktası yerleştirme ve
kapı genişliği / kol yüksekliği gibi ölçümler için.

Kullanım: python Tools/pick_point.py <bölge klasörü> <kare adı> x,y [x,y ...] [--floor-y -0.2]
Yöntem: Karede o piksele en yakın SfM gözlemlerinin (bu karede gerçekten eşleşmiş öznitelik noktaları)
kamera derinlikleri ağırlıklı ortancayla alınır; piksel ışını bu derinlikte 3B'ye çevrilir.
Çıktı: Unity (x, y, z) ve iki nokta verilirse aralarındaki mesafe; --floor-y verilirse zeminden yükseklik.
"""
import argparse
from pathlib import Path
import numpy as np, pycolmap as pc

ap = argparse.ArgumentParser()
ap.add_argument("zone", type=Path); ap.add_argument("image"); ap.add_argument("pts", nargs="+")
ap.add_argument("--radius", type=float, default=25)
ap.add_argument("--floor-y", type=float, default=None)
a = ap.parse_args()
rec = pc.Reconstruction(a.zone / "aligned" / "sparse" / "0")
img = next(i for i in rec.images.values() if i.name == a.image)
cam = rec.cameras[img.camera_id]
T = img.cam_from_world(); R = T.rotation.matrix(); t = T.translation; C = img.projection_center()
obs = [(p.xy, rec.points3D[p.point3D_id].xyz) for p in img.points2D if p.has_point3D()]
xy = np.array([o[0] for o in obs]); X = np.array([o[1] for o in obs])
depth = (X @ R.T + t)[:, 2]
out = []
for s in a.pts:
    u, v = map(float, s.split(","))
    d = np.hypot(xy[:, 0] - u, xy[:, 1] - v)
    sel = d < a.radius
    if sel.sum() < 3: sel = d < np.sort(d)[min(5, len(d) - 1)] + 1e-6
    w = 1 / (d[sel] + 3)
    z = float(np.sum(depth[sel] * w) / np.sum(w))
    ray = np.asarray(cam.cam_from_img(np.array([[u, v]])))[0]   # normalize kamera koordinatı (bozulma giderilmiş)
    pc_ = np.array([ray[0], ray[1], 1.0]) * z
    pw = R.T @ (pc_ - t)
    pu = np.array([pw[0], pw[1], -pw[2]])                       # Unity
    out.append(pu)
    extra = f", zeminden {pu[1] - a.floor_y:.2f} m" if a.floor_y is not None else ""
    print(f"({u:.0f},{v:.0f}) -> Unity ({pu[0]:.2f}, {pu[1]:.2f}, {pu[2]:.2f}) m, {sel.sum()} gözlem{extra}")
if len(out) >= 2:
    print(f"ilk iki nokta arası: {np.linalg.norm(out[0] - out[1]):.2f} m (yatay {np.hypot(*(out[0] - out[1])[[0, 2]]):.2f} m)")
