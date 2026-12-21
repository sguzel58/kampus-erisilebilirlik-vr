"""SfM modelini metrik, Y-yukarı, zemini y=0 olan koordinata taşır (3DGS eğitiminden ÖNCE).

Kullanım:  python Tools/align_scene.py <kök> [--camera-height 1.40] [--model sparse/0]
Girdi : <kök>/sparse/0           Çıktı: <kök>/aligned/sparse/0 + <kök>/aligned/images (kopya) + <kök>/align.json

Yöntem
1. Düşey eksen: telefon dikey tutulduğundan görüntü y ekseni yere bakar. Tüm karelerin kamera-yukarı
   vektörlerinin ortalaması dünya yukarı yönünü verir.
2. Zemin: her kameranın altındaki dar silindirdeki seyrek noktaların düşük yüzdeliği yerel zemindir.
   (Rampada zemin yüksekliği değiştiği için tek düzlem yerine kamera başına yerel zemin kullanılır.)
3. Ölçek: el kamerasının zeminden ortanca yüksekliği --camera-height metre (varsayılan 1,40) kabul edilir.
   Sonuç ±%10 belirsizdir; align.json içindeki ölçek bilinen bir ölçüyle (kapı genişliği, karo) denetlenmelidir.
4. Orijin: ilk karenin altındaki zemin. İlk karenin bakış yönü -Z olur (Unity'de Z çevrilince +Z).
Eksen düzeni sağ ellidir (x sağ, y yukarı, z geri). Unity tarafı localScale.z = -1 ile sol elliye çevirir.
"""
import argparse, json, shutil
from pathlib import Path
import numpy as np
import pycolmap as pc

ap = argparse.ArgumentParser()
ap.add_argument("root", type=Path)
ap.add_argument("--model", default="sparse/0")
ap.add_argument("--camera-height", type=float, default=1.40)
ap.add_argument("--no-copy", action="store_true", help="görüntüleri kopyalama")
ap.add_argument("--up-from-motion", action="store_true", help="düşeyi kamera sağ ekseni ve yürüyüş yönünden kestir")
ap.add_argument("--max-tilt", type=float, default=35, help="zemin normalinin kamera yukarı ortalamasından en fazla sapması (derece)")
a = ap.parse_args()

rec = pc.Reconstruction(a.root / a.model)
imgs = sorted(rec.images.values(), key=lambda i: i.name)
centers = np.array([i.projection_center() for i in imgs])
rots = [i.cam_from_world().rotation.matrix() for i in imgs]       # world->cam
ups = np.array([-R[1] for R in rots])                              # kamera -y ekseni dünyada
fwd = np.array([R[2] for R in rots])                               # kamera +z (bakış)
up = ups.mean(0); up /= np.linalg.norm(up)
if a.up_from_motion:
    # Telefon yana yatırılmaz (kamera x ekseni yatay) ve yürüyüş yolu yataydır: ikisine de en dik doğrultu düşeydir.
    rights = np.array([R[0] for R in rots])
    vel = np.diff(centers, axis=0); vel = vel[np.linalg.norm(vel, axis=1) > 1e-6]
    vel /= np.linalg.norm(vel, axis=1, keepdims=True)
    M = rights.T @ rights + vel.T @ vel
    w_, V_ = np.linalg.eigh(M)
    u2 = V_[:, 0] * (1 if V_[:, 0] @ up > 0 else -1)
    print(f"hareketten düşey: kamera ortalamasından {np.degrees(np.arccos(np.clip(u2 @ up, -1, 1))):.1f}° farklı")
    up = u2
pts = np.array([p.xyz for p in rec.points3D.values()])
errs = np.array([p.error for p in rec.points3D.values()])
pts = pts[errs < np.percentile(errs, 90)]

# Kamera eğimi (yürürken telefon aşağı bakar) ortalamayı saptırır; asıl düşeyi zemin düzlemi verir.
# RANSAC: normali ilk tahmine 35° içinde olan, kameraların altında kalan en kalabalık düzlem.
rng = np.random.default_rng(0)
span0 = np.ptp(centers, axis=0).max()
thr = span0 * .006
below = pts[(pts - centers.mean(0)) @ up < 0]
best_n, best_count = up, 0
for _ in range(4000):
    s3 = below[rng.choice(len(below), 3, replace=False)]
    n = np.cross(s3[1] - s3[0], s3[2] - s3[0]); ln = np.linalg.norm(n)
    if ln < 1e-12: continue
    n /= ln
    if n @ up < 0: n = -n
    if n @ up < np.cos(np.radians(a.max_tilt)): continue
    count = int((np.abs((below - s3[0]) @ n) < thr).sum())
    if count > best_count: best_n, best_count, best_p = n, count, s3[0]
inl = below[np.abs((below - best_p) @ best_n) < thr]
_, _, vt = np.linalg.svd(inl - inl.mean(0))
n = vt[2] if vt[2] @ up > 0 else -vt[2]
print(f"zemin düzlemi: {len(inl)} nokta, kamera ortalamasıyla fark {np.degrees(np.arccos(np.clip(n @ up, -1, 1))):.1f}°")
up = n

# yukarı eksenini y yapan dönüş
def basis(up, forward):
    f = forward - up * forward.dot(up); f /= np.linalg.norm(f)
    x = np.cross(up, -f)          # sağ el: x = y × z, z = -f
    x /= np.linalg.norm(x)
    return np.stack([x, up, -f])  # satırlar yeni eksenler

R = basis(up, fwd[:max(3, len(fwd) // 10)].mean(0))
P = pts @ R.T; C = centers @ R.T
span = np.ptp(C, axis=0).max() or 1.0
radius = max(span * .04, np.median(np.linalg.norm(np.diff(C, axis=0), axis=1)) * 3)
heights = []
for c in C:
    d = np.hypot(P[:, 0] - c[0], P[:, 2] - c[2])
    below = P[(d < radius) & (P[:, 1] < c[1])]
    if len(below) >= 8: heights.append(c[1] - np.percentile(below[:, 1], 8))
if len(heights) < max(5, len(C) // 5):
    raise SystemExit(f"Zemin örneği yetersiz ({len(heights)} kare). --camera-height ile elle ölçek gerekli.")
h = float(np.median(heights))
s = a.camera_height / h
floor0 = C[0][1] - h
t = -s * np.array([C[0][0], floor0, C[0][2]])
M = np.hstack([s * R, t[:, None]])
rec.transform(pc.Sim3d(M))

out = a.root / "aligned"
if out.exists(): shutil.rmtree(out)
(out / "sparse" / "0").mkdir(parents=True)
rec.write(out / "sparse" / "0")
if not a.no_copy:
    shutil.copytree(a.root / "images", out / "images")
C2 = np.array([i.projection_center() for i in sorted(rec.images.values(), key=lambda i: i.name)])
info = {"scale_m_per_unit": s, "assumed_camera_height_m": a.camera_height,
        "camera_height_samples": len(heights), "camera_height_spread_pct": float(np.std(heights) / h * 100),
        "registered_images": len(imgs), "points": len(rec.points3D),
        "extent_m": np.ptp(C2, axis=0).round(2).tolist(),
        "camera_path_unity": [[round(c[0], 3), round(c[1], 3), round(-c[2], 3)] for c in C2],
        "note": "Unity: x, y, -z. Ölçek varsayımdır; kapı/karo ölçüsüyle doğrulayın."}
(a.root / "align.json").write_text(json.dumps(info, indent=1, ensure_ascii=False), encoding="utf-8")
print(f"ölçek {s:.4f} m/birim, kamera yüksekliği yayılımı %{info['camera_height_spread_pct']:.1f}, "
      f"kapsam {info['extent_m']} m")
