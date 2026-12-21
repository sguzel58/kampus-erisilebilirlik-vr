"""Video karelerinden zemin ortofotosu (gerçek fayans/mozaik dokusu).

Kullanım: python Tools/floor_ortho.py <hizalanmış kök (aligned)> <RealPlan.json> <çıktı klasörü> [--res 0.01]
Kamera pozları (COLMAP, hizalanmış) ve zemin yüksekliği (plan) bilindiği için zemin üzerindeki her nokta, onu
gören karelere izdüşürülür. Yakındaki ve dik bakan karelere daha yüksek ağırlık verilerek renkler harmanlanır.
Sonuç: floor.jpg (Unity x→sağ, z→yukarı), floor.json (konum/ölçek), kapsanan hücre maskesi.
Gaussian Splatting'in parlak zeminde ürettiği yansıma ve bulanıklık yerine tutarlı, sabit gerçek zemin dokusu verir.
"""
import argparse, json
from pathlib import Path
import numpy as np, cv2, pycolmap as pc

ap = argparse.ArgumentParser()
ap.add_argument("aligned", type=Path); ap.add_argument("plan", type=Path); ap.add_argument("out", type=Path)
ap.add_argument("--res", type=float, default=.01)
ap.add_argument("--max-dist", type=float, default=5.0)
ap.add_argument("--margin", type=float, default=.6)
ap.add_argument("--only", type=int, default=-1, help="hata ayıklama: yalnız bu sıradaki kare")
a = ap.parse_args()
a.out.mkdir(parents=True, exist_ok=True)
plan = json.loads(a.plan.read_text(encoding="utf-8")); f = plan["floor"]
y0 = plan["spawn"]["y"]
H = np.array(f["h"]).reshape(f["rows"], f["cols"])
nav = (H > -50)
# kapsanacak alan: gezilebilir düğümler + kenar payı
ys, xs = np.nonzero(nav)
c = f["cell"]
xmin = f["x0"] + xs.min() * c - a.margin; xmax = f["x0"] + xs.max() * c + a.margin
zmin = f["z0"] + ys.min() * c - a.margin; zmax = f["z0"] + ys.max() * c + a.margin
W = int((xmax - xmin) / a.res); Hh = int((zmax - zmin) / a.res)
print(f"ortofoto {W}×{Hh} piksel, {a.res * 1000:.0f} mm/piksel")
u, v = np.meshgrid(np.arange(W), np.arange(Hh))
X = xmin + (u + .5) * a.res; Zu = zmax - (v + .5) * a.res          # görüntü üstü = +z (Unity)
world = np.stack([X.ravel(), np.full(X.size, y0), -Zu.ravel()], 1)  # COLMAP hizalı (sağ el, z geri)

rec = pc.Reconstruction(a.aligned / "sparse" / "0")
acc = np.zeros((X.size, 3)); wsum = np.zeros(X.size)
for k_, img in enumerate(sorted(rec.images.values(), key=lambda i: i.name)):
    if a.only >= 0 and k_ != a.only: continue
    cam = rec.cameras[img.camera_id]
    fx, fy, cx, cy, k1, k2, p1, p2 = cam.params
    T = img.cam_from_world(); Rm = T.rotation.matrix(); t = T.translation
    pc_ = world @ Rm.T + t
    z = pc_[:, 2]
    ok = z > .25
    xn = pc_[:, 0] / np.where(ok, z, 1); yn = pc_[:, 1] / np.where(ok, z, 1)
    # bozulma polinomu görüş alanı dışında katlanır: önce bozulmasız görüş alanı içinde kal
    ok &= (np.abs(xn) < 1.05 * cx / fx) & (np.abs(yn) < 1.05 * cy / fy)
    r2 = xn * xn + yn * yn; rad = 1 + k1 * r2 + k2 * r2 * r2
    xd = xn * rad + 2 * p1 * xn * yn + p2 * (r2 + 2 * xn * xn)
    yd = yn * rad + p1 * (r2 + 2 * yn * yn) + 2 * p2 * xn * yn
    px = fx * xd + cx; py = fy * yd + cy
    ok &= (px > 4) & (px < cam.width - 5) & (py > 4) & (py < cam.height - 5)
    center = img.projection_center()
    dist = np.linalg.norm(world - center, axis=1)
    ok &= dist < a.max_dist
    if not ok.any(): continue
    im = cv2.imread(str(a.aligned / "images" / img.name)).astype(np.float32)
    idx = np.nonzero(ok)[0]
    qx, qy = px[idx], py[idx]                                   # çift doğrusal örnekleme
    ix0 = np.floor(qx).astype(int); iy0 = np.floor(qy).astype(int); fx_ = (qx - ix0)[:, None]; fy_ = (qy - iy0)[:, None]
    col = (im[iy0, ix0] * (1 - fx_) * (1 - fy_) + im[iy0, ix0 + 1] * fx_ * (1 - fy_)
           + im[iy0 + 1, ix0] * (1 - fx_) * fy_ + im[iy0 + 1, ix0 + 1] * fx_ * fy_)
    # ağırlık: yakın ve dik bakış (kamera altına yakın) tercih; görüntü kenarı yumuşak
    cosang = np.abs((center - world[idx])[:, 1]) / dist[idx]
    edge = np.minimum.reduce([px[idx], cam.width - px[idx], py[idx], cam.height - py[idx]]) / 40
    w = (cosang ** 2) / (dist[idx] ** 3) * np.clip(edge, 0, 1)
    acc[idx] += col * w[:, None]; wsum[idx] += w
cover = wsum > 0
outimg = np.zeros((X.size, 3), np.float32)
outimg[cover] = acc[cover] / wsum[cover, None]
outimg = outimg.reshape(Hh, W, 3)
mask = cover.reshape(Hh, W).astype(np.uint8) * 255
# küçük delikleri doldur
holes = (mask == 0).astype(np.uint8)
outimg = cv2.inpaint(np.clip(outimg, 0, 255).astype(np.uint8), holes, 6, cv2.INPAINT_TELEA)
cv2.imwrite(str(a.out / "floor.jpg"), outimg, [cv2.IMWRITE_JPEG_QUALITY, 92])
cv2.imwrite(str(a.out / "cover.png"), mask)
# plan ızgarasının her düğümü için: video bu noktayı gerçekten gördü mü (Unity yalnız görülen yerlere doku çizer)
cm = cover.reshape(Hh, W)
seen_nodes = []
for j in range(f["rows"]):
    for i in range(f["cols"]):
        x = f["x0"] + i * c; z = f["z0"] + j * c
        pu = int((x - xmin) / a.res); pv = int((zmax - z) / a.res)
        r_ = int(.15 / a.res)
        ok_ = 0 <= pu < W and 0 <= pv < Hh and cm[max(0, pv - r_):pv + r_ + 1, max(0, pu - r_):pu + r_ + 1].mean() > .9
        seen_nodes.append(1 if ok_ else 0)
# yumuşak sınır alanı: (sürülebilir ∧ görülmüş) maskesi bulanıklaştırılır; Unity 0,5 eş-çizgisini enterpolasyonla çizer
Mnode = (np.array(seen_nodes, np.float32).reshape(f["rows"], f["cols"]) * nav.astype(np.float32))
field = cv2.GaussianBlur(Mnode, (0, 0), 1.3)
field = np.where(nav, field, np.minimum(field, .45))      # sürülemez düğüm asla içeride sayılmaz
info = {"x0": xmin, "z0": zmin, "width": W * a.res, "depth": Hh * a.res, "y": y0, "pixels": [W, Hh],
        "coverage": float(cover.mean()), "nodes": seen_nodes, "field": [round(float(x), 3) for x in field.ravel()]}
(a.out / "floor.json").write_text(json.dumps(info, indent=1), encoding="utf-8")
print(f"kapsama %{cover.mean() * 100:.0f}, yazıldı {a.out}")
