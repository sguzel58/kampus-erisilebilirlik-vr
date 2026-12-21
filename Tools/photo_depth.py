"""Tek fotoğraftan metrik derinlik yüzeyi (bina önü bölgesi).

Kullanım: python Tools/photo_depth.py <foto.jpg> <çıktı klasörü> [--vfov 69.4] [--door 300,590] [--grid 4]
Çıktılar (<çıktı>/):
  photo.jpg          doku
  depth.bin          float32 ızgara (rows×cols), metre, Unity mesh için
  photo.json         ızgara boyutu, içsel parametreler, kameranın Unity'deki konumu/dönüşü, kapı konumu
  points.ply         yüzey noktaları (3DGS PLY biçiminde) -> make_plan.py ile çarpışma planı
  align.json         make_plan.py için kamera rotası (fotoğraf noktasından kapıya düz çizgi)
Yöntem: Depth Anything V2 Metric Outdoor (Small) ile piksel başına metre. Fotoğrafın alt üçte birindeki zemine
RANSAC düzlemi oturtulur: düzlemin normali düşey eksen, kameranın düzleme uzaklığı göz yüksekliğidir.
Dünya: zemin y=0, kamera (0, h, 0), bakış yönünün yatay izdüşümü +Z (Unity, sol el).
Görüş alanı EXIF olmadığından telefon ana kamerası varsayımıdır (26 mm eşdeğer → uzun kenar 69,4°).
"""
import argparse, json, struct
from pathlib import Path
import numpy as np
from PIL import Image
import cv2

ap = argparse.ArgumentParser()
ap.add_argument("photo"); ap.add_argument("out")
ap.add_argument("--vfov", type=float, default=69.4)
ap.add_argument("--door", default="300,590", help="kapının fotoğraftaki piksel konumu (x,y)")
ap.add_argument("--grid", type=int, default=4, help="mesh ızgara adımı (piksel)")
ap.add_argument("--max-depth", type=float, default=40)
ap.add_argument("--camera-height", type=float, default=1.50)
ap.add_argument("--model", default="depth-anything/Depth-Anything-V2-Metric-Outdoor-Base-hf")
ap.add_argument("--pad", type=float, default=.4, help="yanlara uzatma (fotoğraf genişliğinin oranı)")
ap.add_argument("--pad-top", type=float, default=.15)
ap.add_argument("--pad-left", type=float, default=.12, help="sol uzatma: aynalama kapıya ulaşmasın")
ap.add_argument("--tile", default="-0.75,1.7,1.0", help="parke dokusu: merkez x, yakın kenar z, kenar (m)")
a = ap.parse_args()
out = Path(a.out); out.mkdir(parents=True, exist_ok=True)

img = Image.open(a.photo).convert("RGB")
W, H = img.size
import torch
from transformers import pipeline
pipe = pipeline("depth-estimation", model=a.model, device="cpu")
res = pipe(img)
depth = res["predicted_depth"]
depth = torch.nn.functional.interpolate(depth[None] if depth.dim() == 3 else depth[None, None], size=(H, W), mode="bicubic", align_corners=False)[0, 0].numpy()
depth = np.clip(depth, .3, a.max_depth)
print(f"derinlik: {np.percentile(depth, [5, 50, 95]).round(2)} m")

f = (H / 2) / np.tan(np.radians(a.vfov / 2))
cx, cy = W / 2, H / 2
ys, xs = np.mgrid[0:H, 0:W]
# kamera koordinatı (Unity benzeri: x sağ, y yukarı, z ileri); derinlik = z
Z = depth; X = (xs - cx) / f * Z; Y = -(ys - cy) / f * Z
P = np.stack([X, Y, Z], -1)

# zemin: alt üçte bir, RANSAC düzlemi
sample = P[int(H * .66):, ::4].reshape(-1, 3)
rng = np.random.default_rng(1); best = (0, None)
for _ in range(3000):
    s = sample[rng.choice(len(sample), 3, replace=False)]
    n = np.cross(s[1] - s[0], s[2] - s[0]); ln = np.linalg.norm(n)
    if ln < 1e-9: continue
    n /= ln
    if n[1] < 0: n = -n
    if n[1] < .7: continue
    cnt = int((np.abs((sample - s[0]) @ n) < .05).sum())
    if cnt > best[0]: best = (cnt, (n, s[0]))
n, p0 = best[1]
inl = sample[np.abs((sample - p0) @ n) < .05]
_, _, vt = np.linalg.svd(inl - inl.mean(0), full_matrices=False); n = vt[2] if vt[2][1] > 0 else -vt[2]
cam_h = float(-(inl.mean(0) @ n))   # kamera (orijin) zeminin üstünde
pitch = float(np.degrees(np.arcsin(np.clip(-n[2], -1, 1))))
# Metrik model ölçeği sapabilir: el telefonu yüksekliği ~1,50 m kabul edilerek ölçek düzeltilir
k = a.camera_height / cam_h; print(f"ölçek düzeltmesi x{k:.2f} (model kamera yüksekliği {cam_h:.2f} m)")
P = P * k; depth = depth * k; cam_h = a.camera_height
print(f"zemin: {len(inl)} nokta, kamera yüksekliği {cam_h:.2f} m, eğim {pitch:.1f}°")
# dünya dönüşümü: up=n, ileri = kamera z'nin yataya izdüşümü
fwd = np.array([0, 0, 1.0]) - n * n[2]; fwd /= np.linalg.norm(fwd)
right = np.cross(n, fwd)            # sol el: x = y × z  → right = up × forward
Rw = np.stack([right, n, fwd])      # satırlar: dünya eksenleri kamera koordinatında
world = P @ Rw.T; world[..., 1] += cam_h
cam_rot = Rw                        # kamera -> dünya

g = a.grid
# --- Zemin düzleştirme ve kenar uzatma (ızgara çözünürlüğünde) ---
rows0, cols0 = (H + g - 1) // g, (W + g - 1) // g
padL = int(a.pad_left * cols0); padR = int(a.pad * cols0); padT = int(a.pad_top * rows0)
rows, cols = rows0 + padT, cols0 + padL + padR
grid = np.zeros((rows, cols), np.float32)
base = depth[::g, ::g]
for j in range(rows):
    py = (j - padT) * g
    for_i = np.arange(cols)
    px = (for_i - padL) * g
    r = np.stack([(px - cx) / f, np.full(cols, -(py - cy) / f), np.ones(cols)], 1)   # kamera ışını (z=1)
    dy_w = r @ Rw[1]                                                                  # dünya y bileşeni
    inside = (px >= 0) & (px < W) & (py >= 0) & (py < H)
    jj = np.clip(py // g, 0, base.shape[0] - 1); ii = np.clip(px // g, 0, base.shape[1] - 1)
    z = base[jj, ii].copy()
    t_ground = np.where(dy_w < -1e-4, cam_h / np.maximum(-dy_w, 1e-4), np.inf)       # zemine çarpma (z=t)
    # fotoğraf içinde: zemine yakın noktaları tam düzleme oturt (dalgalanmayı giderir)
    yw = cam_h + dy_w * z
    snap = inside & (yw < .18) & np.isfinite(t_ground)
    z = np.where(snap, t_ground, z)
    # fotoğraf dışında: ışın 40 m içinde zemine çarpıyorsa boş bırak (zemin düzlemi görünür), yoksa kenarı uzat
    z = np.where(~inside & (t_ground < 40), -1, z)
    grid[j] = z
grid.astype(np.float32).tofile(out / "depth.bin")
# genişletilmiş doku: kenar pikselleri tekrar + uzaklaştıkça artan bulanıklık
arr0 = np.asarray(img)
ext = cv2.copyMakeBorder(arr0, padT * g, rows * g - padT * g - H, padL * g, cols * g - padL * g - W, cv2.BORDER_REFLECT)
blur = cv2.GaussianBlur(ext, (0, 0), 14)
yy, xx = np.mgrid[0:ext.shape[0], 0:ext.shape[1]]
dist = np.maximum.reduce([padL * g - xx, xx - (padL * g + W - 1), padT * g - yy, np.zeros_like(xx)])
wgt = np.clip(dist / 140.0, 0, 1)[..., None] * .85
ext = (ext * (1 - wgt) + blur * wgt).astype(np.uint8)
Image.fromarray(ext).save(out / "photo.jpg", quality=93)
W2, H2 = ext.shape[1], ext.shape[0]
# parke dokusu: kameranın 2–4,4 m önündeki zemini yukarıdan bakışa düzelt (Unity'de aynalı döşenir)
T = 512; tx, tz, side = map(float, a.tile.split(","))
gx, gz = np.meshgrid(np.linspace(tx - side / 2, tx + side / 2, T), np.linspace(tz + side, tz, T))
wp = np.stack([gx, np.zeros_like(gx), gz], -1) - np.array([0, cam_h, 0])
cp = wp @ Rw                      # dünya -> kamera (Rw satırları dünya eksenleri)
gpx = (f * cp[..., 0] / cp[..., 2] + cx).astype(np.float32); gpy = (-f * cp[..., 1] / cp[..., 2] + cy).astype(np.float32)
tile = cv2.remap(arr0, gpx, gpy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
# gölge/ışık lekelerini sil: düşük frekanslı aydınlatmayı böl, taş dokusunu koru
tf = tile.astype(np.float32); low = cv2.GaussianBlur(tf, (0, 0), 60)
tile = np.clip(tf / np.maximum(low, 1) * np.median(tf, axis=(0, 1)), 0, 255).astype(np.uint8)
# dikişsiz karo: yarım kaydırılmış kopyayla merkezden kenara çapraz geçiş (Unity'de Repeat ile döşenir)
tf = tile.astype(np.float32); sh = np.roll(np.roll(tf, T // 2, 0), T // 2, 1)
ramp = 1 - np.abs(np.linspace(-1, 1, T)); wgt2 = np.minimum.outer(ramp, ramp)[..., None]; wgt2 = np.clip(wgt2 * 3, 0, 1)
tile = np.clip((tf * wgt2 + sh * (1 - wgt2)) * 1.15, 0, 255).astype(np.uint8)
Image.fromarray(tile).save(out / "ground.jpg", quality=92)
dx, dy = map(int, a.door.split(","))
door = world[dy, dx]
# Unity Quaternion: dünya = Rw @ kamera, yani kamera->dünya dönüşü Rw
def quat(m):
    t = np.trace(m)
    if t > 0:
        s = np.sqrt(t + 1) * 2; return [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, .25 * s]
    i = int(np.argmax(np.diag(m)))
    if i == 0:
        s = np.sqrt(1 + m[0, 0] - m[1, 1] - m[2, 2]) * 2; return [.25 * s, (m[0, 1] + m[1, 0]) / s, (m[0, 2] + m[2, 0]) / s, (m[2, 1] - m[1, 2]) / s]
    if i == 1:
        s = np.sqrt(1 + m[1, 1] - m[0, 0] - m[2, 2]) * 2; return [(m[0, 1] + m[1, 0]) / s, .25 * s, (m[1, 2] + m[2, 1]) / s, (m[0, 2] - m[2, 0]) / s]
    s = np.sqrt(1 + m[2, 2] - m[0, 0] - m[1, 1]) * 2; return [(m[0, 2] + m[2, 0]) / s, (m[1, 2] + m[2, 1]) / s, .25 * s, (m[1, 0] - m[0, 1]) / s]
q = quat(Rw)     # kamera ekseninden dünyaya
info = {"width": W2, "height": H2, "grid": g, "cols": cols, "rows": rows, "fx": f, "fy": f, "cx": cx + padL * g, "cy": cy + padT * g, "groundTile": side, "padL": padL, "padT": padT,
        "camera": {"x": 0, "y": round(cam_h, 3), "z": 0}, "rotation": {"x": q[0], "y": q[1], "z": q[2], "w": q[3]},
        "door": {"x": round(float(door[0]), 3), "y": 0, "z": round(float(door[2]), 3)}, "pitch_deg": pitch,
        "model": a.model, "vfov_assumed": a.vfov}
(out / "photo.json").write_text(json.dumps(info, indent=1), encoding="utf-8")
print("kapı (dünya):", door.round(2))

# make_plan girdileri: noktalar 3DGS PLY olarak (sağ el: z çevrilir, make_plan geri çevirir)
pts = world[::2, ::2].reshape(-1, 3); col = np.asarray(img)[::2, ::2].reshape(-1, 3) / 255.0
ok = (depth[::2, ::2].reshape(-1) < a.max_depth * .95)
pts, col = pts[ok], col[ok]
props = ["x", "y", "z", "f_dc_0", "f_dc_1", "f_dc_2", "opacity", "scale_0", "scale_1", "scale_2", "rot_0", "rot_1", "rot_2", "rot_3"]
arr = np.zeros((len(pts), len(props)), np.float32)
arr[:, 0], arr[:, 1], arr[:, 2] = pts[:, 0], pts[:, 1], -pts[:, 2]
arr[:, 3:6] = (col - .5) / .28209
arr[:, 6] = 4.0; arr[:, 7:10] = np.log(.02); arr[:, 10] = 1
hdr = "ply\nformat binary_little_endian 1.0\nelement vertex %d\n" % len(arr) + "".join(f"property float {p}\n" for p in props) + "end_header\n"
(out / "points.ply").write_bytes(hdr.encode() + arr.tobytes())
# kamera rotası: fotoğraf noktasından kapının 1,5 m önüne
steps = np.linspace(0, 1, 40)[:, None]
end = np.array([door[0], 0, door[2] - 1.5])
path = (np.array([0, 0, 0]) * (1 - steps) + end * steps); path[:, 1] = 1.40
(out / "align.json").write_text(json.dumps({"assumed_camera_height_m": 1.40, "camera_path_unity": path.round(3).tolist()}), encoding="utf-8")
print("yazıldı:", out)
