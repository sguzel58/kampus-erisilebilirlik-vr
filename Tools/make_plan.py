"""Eğitilmiş 3DGS PLY'den Unity çarpışma planı (RealPlan.json) üretir.

Kullanım:
  python Tools/make_plan.py <splat.ply> <align.json> <çıktı RealPlan.json> --splat Splats/okul_hol.ply [--mobile ...]

Girdi PLY, align_scene.py ile hizalanmış veriden eğitildiği için metrik ve Y-yukarıdır. Unity koordinatı (x, y, -z).
1. Zemin: el kamerası yüksekliği (align.json, varsayılan 1,40 m) rota boyunca yumuşatılır; her hücrenin zemini
   en yakın rota örneğinin kamera yüksekliği eksi 1,40 m'dir. Parlak mozaik zeminin splat'ta oluşturduğu
   "yansıma" Gaussian'ları zemin altında kaldığı için hücre bazlı kestirim yerine bu yol kullanılır.
2. Engel: zeminden 0,40–1,60 m yükseklikte opak, küçük Gaussian yoğunluğu olan hücre (duvar, korkuluk, radyatör).
3. Gezilebilir alan: rotadan başlayıp engel olmayan hücrelere taşkın doldurma (en fazla 3 m yanal).
   Kenara görünmez kutular konur; zemin MeshCollider'ı yalnız gezilebilir hücrelerde üretilir.
4. Ölçüm: rota boyunca en dar serbest genişlik (Kind.Corridor).
"""
import argparse, json
from pathlib import Path
import numpy as np

ap = argparse.ArgumentParser()
ap.add_argument("ply"); ap.add_argument("align"); ap.add_argument("out")
ap.add_argument("--splat", required=True); ap.add_argument("--mobile", default="")
ap.add_argument("--title", default="Giriş holü ve iç rampa")
ap.add_argument("--cell", type=float, default=.10)
ap.add_argument("--zone", default="Giriş holü")
ap.add_argument("--portal-target", default="", help="rota sonunda geçilecek sonraki sahne")
ap.add_argument("--portal-label", default="")
ap.add_argument("--start-offset", type=float, default=0.0, help="başlangıcı rotada bu kadar metre ileri al")
ap.add_argument("--floor-photo", default="", help="Resources altındaki zemin ortofotosu klasörü")
ap.add_argument("--min-hits", type=int, default=3)
ap.add_argument("--min-op", type=float, default=.15)
ap.add_argument("--band-top", type=float, default=1.6)
ap.add_argument("--lateral", type=float, default=2.2)
a = ap.parse_args()

def read_ply(path):
    data = Path(path).read_bytes()
    end = data.index(b"end_header\n") + len(b"end_header\n")
    header = data[:end].decode("ascii").splitlines()
    n = next(int(l.split()[2]) for l in header if l.startswith("element vertex"))
    props = [l.split()[2] for l in header if l.startswith("property float")]
    arr = np.frombuffer(data, dtype="<f4", count=n * len(props), offset=end).reshape(n, len(props))
    return {p: arr[:, i] for i, p in enumerate(props)}

v = read_ply(a.ply)
op = 1 / (1 + np.exp(-v["opacity"]))
size = np.exp(np.max([v["scale_0"], v["scale_1"], v["scale_2"]], axis=0))
keep = (op > a.min_op) & (size < .15)
P = np.stack([v["x"], v["y"], -v["z"]], 1)[keep]          # Unity düzeni
print(f"{len(op)} Gaussian, yüzey için {len(P)} seçildi")
align = json.loads(Path(a.align).read_text(encoding="utf-8"))
cam = np.array(align["camera_path_unity"]); eye = align["assumed_camera_height_m"]
# rota zemin yüksekliği: kamera y - göz, 9 örneklik kayan ortanca + ortalama
g = cam[:, 1] - eye
g = np.array([np.median(g[max(0, i - 4):i + 5]) for i in range(len(g))])
g = np.convolve(np.pad(g, 4, mode="edge"), np.ones(9) / 9, mode="valid")
path = cam.copy(); path[:, 1] = g

c = a.cell
lo = path[:, [0, 2]].min(0) - 3.2; hi = path[:, [0, 2]].max(0) + 3.2
cols, rows = (np.ceil((hi - lo) / c).astype(int) + 1)
gx = lo[0] + (np.arange(cols) + .5) * c; gz = lo[1] + (np.arange(rows) + .5) * c
GX, GZ = np.meshgrid(gx, gz)
d2 = (GX[..., None] - path[:, 0]) ** 2 + (GZ[..., None] - path[:, 2]) ** 2
near = d2.argmin(-1); dist = np.sqrt(d2.min(-1))
# Zemin = splat'ta görülen yatay katman. align_scene.py baskın zemin düzlemini yatay yaptığı için rotanın
# 1,5 m çevresindeki noktaların yükseklik histogramının tepesi zemindir. Fiziksel zemin görsel zemine oturur;
# kamera yüksekliği (yürüyüş salınımı ±10 cm) yalnız ölçek için kullanılır.
dp = np.sqrt(((P[:, None, [0, 2]] - path[None, ::4, [0, 2]]) ** 2).sum(-1)).min(1) if len(P) < 400000 else np.zeros(len(P))
low = P[(dp < 1.5) & (P[:, 1] > -1.0) & (P[:, 1] < .6), 1]
hist, edges = np.histogram(low, bins=np.arange(-1.0, .6, .02))
k = int(hist.argmax()); peak = float((edges[k] + edges[k + 1]) / 2)
floor = np.full(GX.shape, peak)
path[:, 1] = peak
RGB = np.clip(.5 + .28209 * np.stack([v["f_dc_0"], v["f_dc_1"], v["f_dc_2"]], 1)[keep], 0, 1)
fl = (dp < 1.5) & (np.abs(P[:, 1] - peak) < .06)
floor_rgb = np.median(RGB[fl], 0) if fl.sum() > 50 else np.array([.80, .74, .64])
print(f"görsel zemin yüksekliği {peak:+.2f} m ({hist[k]} nokta), rota kamera yüksekliği ortancası {np.median(cam[:, 1] - peak):.2f} m")

ix = np.floor((P[:, 0] - lo[0]) / c).astype(int); iz = np.floor((P[:, 2] - lo[1]) / c).astype(int)
ok = (ix >= 0) & (ix < cols) & (iz >= 0) & (iz < rows)
ix, iz, Y = ix[ok], iz[ok], P[ok, 1]
rel = Y - floor[iz, ix]
band = (rel > .40) & (rel < a.band_top)
hits = np.zeros((rows, cols), int); np.add.at(hits, (iz[band], ix[band]), 1)
blocked = hits >= a.min_hits
# rotanın 45 cm yakını her zaman açık: yürüyen kişi oradan geçti, sandalye eni (0,71 m) sığmalı
blocked &= dist > .45
def flood(limit):
    out = np.zeros_like(blocked)
    st = [(int((p[2] - lo[1]) / c), int((p[0] - lo[0]) / c)) for p in path]
    while st:
        j, i = st.pop()
        if not (0 <= j < rows and 0 <= i < cols) or out[j, i] or blocked[j, i] or dist[j, i] > limit: continue
        out[j, i] = True
        st += [(j + 1, i), (j - 1, i), (j, i + 1), (j, i - 1)]
    return out
measured = flood(3.2)          # ölçüm için: yalnız gerçek engeller sınırlar
seen = flood(a.lateral)        # sürüş alanı: rotadan en fazla --lateral m sapma (görüntünün net olduğu şerit)
print(f"gezilebilir alan {seen.sum() * c * c:.1f} m², engel hücresi {blocked.sum()}, ızgara {cols}×{rows}")

edge = np.zeros_like(seen)
pad = np.pad(seen, 1)
for dj in (-1, 0, 1):
    for di in (-1, 0, 1):
        edge |= pad[1 + dj:rows + 1 + dj, 1 + di:cols + 1 + di]
edge &= ~seen
boxes = []
for j in range(rows):
    i = 0
    while i < cols:
        if not edge[j, i]: i += 1; continue
        s = i
        while i < cols and edge[j, i]: i += 1
        base = float(floor[j, s:i].mean())
        name = "Duvar / korkuluk" if blocked[max(0, j - 1):j + 2, max(0, s - 1):i + 1].any() else "Taranan alanın sınırı"
        boxes.append({"name": name, "ground": False,
                      "center": {"x": round(float(lo[0] + (s + i) / 2 * c), 3), "y": round(base + .9, 3), "z": round(float(lo[1] + (j + .5) * c), 3)},
                      "size": {"x": round((i - s) * c, 3), "y": 1.6, "z": round(c, 3)}, "euler": {"x": 0, "y": 0, "z": 0}})
print(f"{len(boxes)} sınır kutusu")

# Rota boyunca serbest genişlik
narrow, narrow_at = 9.0, None
for k in range(2, len(path) - 2):
    t = path[k + 2] - path[k - 2]; L = np.hypot(t[0], t[2])
    if L < 1e-3: continue
    n = np.array([-t[2], t[0]]) / L; w = 0
    for sgn in (1, -1):
        for s in np.arange(c / 2, 3.2, c / 2):
            x, z = path[k, 0] + n[0] * s * sgn, path[k, 2] + n[1] * s * sgn
            i = int((x - lo[0]) / c); j = int((z - lo[1]) / c)
            if not (0 <= j < rows and 0 <= i < cols) or not measured[j, i]: w += s; break
        else: w += 3.2
    if w < narrow: narrow, narrow_at = w, path[k]
def pt(p): return {"x": round(float(p[0]), 3), "y": round(float(p[1]), 3), "z": round(float(p[2]), 3)}
markers = []
if narrow_at is not None:
    back = narrow_at.copy(); k = int(np.argmin(np.linalg.norm(path - narrow_at, axis=1))); back = path[max(0, k - 6)]
    markers.append({"id": "G1 • En dar geçiş", "zone": a.zone, "kind": 1, "position": pt(narrow_at), "spawn": pt(back), "value": round(narrow, 2)})
print(f"en dar serbest genişlik {narrow:.2f} m (ölçek varsayımına bağlı)")
# Dönüş alanı (PDF: sandalye yerinde dönemez, ~150 cm boş daire gerekir): rota üzerinde gerçek engellere göre
# çizilebilecek en büyük boş dairenin çapı
import cv2
free = measured.astype(np.uint8)
dt = cv2.distanceTransform(free, cv2.DIST_L2, 5) * c
best_d, best_p = 0.0, None
for p in path:
    i = int((p[0] - lo[0]) / c); j = int((p[2] - lo[1]) / c)
    if 0 <= j < rows and 0 <= i < cols and 2 * dt[j, i] > best_d: best_d, best_p = float(2 * dt[j, i]), p
if best_p is not None:
    k = int(np.argmin(np.linalg.norm(path - best_p, axis=1)))
    markers.append({"id": "D1 • Dönüş alanı", "zone": a.zone, "kind": 7, "position": pt(best_p), "spawn": pt(path[max(0, k - 6)]), "value": round(min(best_d, 3.0), 2)})
    print(f"rotadaki en geniş dönüş dairesi {best_d:.2f} m")

# Zemin köşe yükseklikleri (cols+1 × rows+1 düğüm) — gezilebilir hücrelerin köşeleri
H = np.full((rows + 1, cols + 1), -99.0)
for j, i in zip(*np.nonzero(seen)):
    for dj in (0, 1):
        for di in (0, 1):
            H[j + dj, i + di] = floor[j, i] if H[j + dj, i + di] < -50 else (H[j + dj, i + di] + floor[j, i]) / 2
# Başlangıç: rotada --start-offset m ileride. Video ileri baktığı için ilk karenin altındaki zemin hiç görülmemiştir.
cum = np.r_[0, np.cumsum(np.hypot(np.diff(path[:, 0]), np.diff(path[:, 2])))]
s0 = int(np.searchsorted(cum, a.start_offset)); s0 = min(s0, len(path) - 2)
path = path[s0:]
# başlangıç yönü: rotada başlangıçtan 2,5 m uzaklaşılan ilk noktaya doğru (ilk karelerdeki dönüşten etkilenmez)
far = next((p for p in path if np.hypot(p[0] - path[0, 0], p[2] - path[0, 2]) > 2.5), path[-1])
yaw = float(np.degrees(np.arctan2(far[0] - path[0, 0], far[2] - path[0, 2])))
plan = {"title": a.title, "splat": a.splat, "splatMobile": a.mobile, "mirrorZ": True, "floorPhoto": a.floor_photo,
        "floorColor": {"r": round(float(floor_rgb[0]), 3), "g": round(float(floor_rgb[1]), 3), "b": round(float(floor_rgb[2]), 3), "a": 1},
        "spawn": pt(path[0]), "spawnYaw": round(yaw, 1), "offset": {"x": 0, "y": 0, "z": 0},
        "rotation": {"x": 0, "y": 0, "z": 0}, "scale": 1,
        "floor": {"x0": round(float(lo[0]), 3), "z0": round(float(lo[1]), 3), "cell": c, "cols": int(cols + 1), "rows": int(rows + 1),
                  "h": H.round(3).ravel().tolist()},
        "colliders": boxes, "markers": markers,
        "route": [pt(p) for p in path[::3]]}
if a.portal_target:
    plan["portals"] = [{"position": pt(path[-1]), "radius": .9, "target": a.portal_target, "label": a.portal_label}]
Path(a.out).write_text(json.dumps(plan, ensure_ascii=False), encoding="utf-8")
print("yazıldı:", a.out)
