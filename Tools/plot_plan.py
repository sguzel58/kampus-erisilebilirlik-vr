"""RealPlan.json haritasını splat noktalarıyla üstten çizer (yeşil: gezilebilir, kırmızı: sınır kutusu, mavi: işaret).
Kullanım: python Tools/plot_plan.py <RealPlan.json> <splat.ply> <çıktı.png>"""
import sys, json, cv2, numpy as np
from pathlib import Path
plan = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8")); f = plan["floor"]
data = Path(sys.argv[2]).read_bytes(); end = data.index(b"end_header\n") + 11
hd = data[:end].decode().splitlines(); n = next(int(l.split()[2]) for l in hd if l.startswith("element vertex"))
props = [l.split()[2] for l in hd if l.startswith("property")]
A = np.frombuffer(data, "<f4", n * len(props), end).reshape(n, len(props)); v = {p: A[:, i] for i, p in enumerate(props)}
op = 1 / (1 + np.exp(-v["opacity"])); X, Y, Z = v["x"], v["y"], -v["z"]
px = 40; c = f["cell"]; W = int((f["cols"] - 1) * c * px); H = int((f["rows"] - 1) * c * px)
img = np.full((H, W, 3), 255, np.uint8)
def uv(x, z): return ((x - f["x0"]) * px).astype(int), (H - 1 - (z - f["z0"]) * px).astype(int)
h = np.array(f["h"]).reshape(f["rows"], f["cols"])
for j in range(f["rows"] - 1):
    for i in range(f["cols"] - 1):
        if (h[j:j + 2, i:i + 2] > -50).all():
            u, w = int(i * c * px), int(H - (j + 1) * c * px)
            cv2.rectangle(img, (u, w), (u + int(c * px), w + int(c * px)), (190, 240, 190), -1)
sel = op > .25
u, w = uv(X[sel], Z[sel]); m = (u >= 0) & (u < W) & (w >= 0) & (w < H)
col = np.clip(np.stack([v["f_dc_2"], v["f_dc_1"], v["f_dc_0"]], 1)[sel][m] * .28 + .5, 0, 1) * 255
img[w[m], u[m]] = (img[w[m], u[m]] * .3 + col * .7).astype(np.uint8)
for b in plan["colliders"]:
    x0 = b["center"]["x"] - b["size"]["x"] / 2; z0 = b["center"]["z"] - b["size"]["z"] / 2
    p0 = uv(np.array([x0]), np.array([z0 + b["size"]["z"]])); p1 = uv(np.array([x0 + b["size"]["x"]]), np.array([z0]))
    cv2.rectangle(img, (int(p0[0][0]), int(p0[1][0])), (int(p1[0][0]), int(p1[1][0])), (0, 0, 220), 1)
for mk in plan["markers"]:
    p = uv(np.array([mk["position"]["x"]]), np.array([mk["position"]["z"]]))
    cv2.circle(img, (int(p[0][0]), int(p[1][0])), 6, (220, 80, 0), -1)
s = plan["spawn"]; p = uv(np.array([s["x"]]), np.array([s["z"]])); cv2.circle(img, (int(p[0][0]), int(p[1][0])), 7, (0, 0, 0), 2)
if len(sys.argv) > 4:   # isteğe bağlı: align.json kamera rotası
    cp = np.array(json.loads(Path(sys.argv[4]).read_text(encoding="utf-8"))["camera_path_unity"])
    u, w = uv(cp[:, 0], cp[:, 2])
    for k in range(len(cp)): cv2.circle(img, (int(u[k]), int(w[k])), 2, (200, 0, 200), -1)
cv2.imwrite(sys.argv[3], img)
