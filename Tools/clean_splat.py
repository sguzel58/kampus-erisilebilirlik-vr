"""3DGS PLY temizleme ve Quest sürümü üretme.

Kullanım: python Tools/clean_splat.py <girdi.ply> <align.json> <çıktı.ply> [--mobile çıktı_quest.ply --mobile-max 400000]
1. Kamera merkezlerine --near metreden yakın Gaussian'lar atılır: eğitim kameralarının önünde oluşan "sis"
   (floater) VR'da gözün dibinde bulanık çizgiler olarak görünür.
2. En büyük ekseni --max-scale metreden büyük olanlar atılır (uzun şeritler).
3. Görünmez kadar şeffaf olanlar (opaklık < 0,02) atılır.
Quest sürümü: SH derecesi 0 (yalnız temel renk), önem = opaklık × alan sıralamasıyla en çok --mobile-max Gaussian.
"""
import argparse, json
from pathlib import Path
import numpy as np

ap = argparse.ArgumentParser()
ap.add_argument("ply"); ap.add_argument("align"); ap.add_argument("out")
ap.add_argument("--near", type=float, default=.45)
ap.add_argument("--max-scale", type=float, default=.6)
ap.add_argument("--needle", type=float, default=14, help="en büyük/en küçük eksen oranı sınırı")
ap.add_argument("--mobile", default="")
ap.add_argument("--floor-y", type=float, default=None, help="görsel zemin yüksekliği (zemin ortofotosu kullanılıyorsa)")
ap.add_argument("--floor-radius", type=float, default=1.3, help="rota çevresinde zemin Gaussian'larının atılacağı yarıçap")
ap.add_argument("--mobile-max", type=int, default=400000)
a = ap.parse_args()

data = Path(a.ply).read_bytes()
end = data.index(b"end_header\n") + len(b"end_header\n")
header = data[:end].decode("ascii").splitlines()
n = next(int(l.split()[2]) for l in header if l.startswith("element vertex"))
props = [l.split()[2] for l in header if l.startswith("property float")]
arr = np.frombuffer(data, "<f4", n * len(props), end).reshape(n, len(props))
col = {p: i for i, p in enumerate(props)}
xyz = arr[:, [col["x"], col["y"], col["z"]]]
op = 1 / (1 + np.exp(-arr[:, col["opacity"]]))
sc = np.exp(arr[:, [col["scale_0"], col["scale_1"], col["scale_2"]]])
cams = np.array(json.loads(Path(a.align).read_text(encoding="utf-8"))["camera_path_unity"])
cams[:, 2] *= -1                                     # eğitim (sağ el) koordinatı
near = np.zeros(n, bool)
for i in range(0, n, 200000):
    d = np.linalg.norm(xyz[i:i + 200000, None, :] - cams[None, :, :], axis=2).min(1)
    near[i:i + 200000] = d < a.near
big = sc.max(1) > a.max_scale
faint = op < .02
# İğne/şerit Gaussian: bir ekseni diğerinden çok uzun ve kendisi büyük. Eğitim açısından bakıldığında görünmez,
# oturma yüksekliğinden ve yandan bakıldığında "ışık kırılması" gibi parlak çizgiler yapar.
needle = (sc.max(1) / np.maximum(sc.min(1), 1e-6) > a.needle) & (sc.max(1) > .06)
keep = ~(near | big | faint | needle)
if a.floor_y is not None:
    # Zemin ortofotosu çizilen şeritte splat'ın kendi zemin/yansıma Gaussian'ları gereksiz ve aynı derinlikte
    # oldukları için z-fighting (blok blok titreme) yapar: rota çevresinde zemin seviyesi altındakileri at.
    dpath = np.full(n, np.inf)
    for i in range(0, n, 200000):
        dd = np.hypot(xyz[i:i + 200000, None, 0] - cams[None, :, 0], xyz[i:i + 200000, None, 2] - cams[None, :, 2]).min(1)
        dpath[i:i + 200000] = dd
    under = (xyz[:, 1] < a.floor_y + .07) & (dpath < a.floor_radius)
    keep &= ~under
    print(f"zemin şeridi altı: {under.sum()} atıldı -> {keep.sum()}")
print(f"{n} Gaussian: yakın sis {near.sum()}, büyük {big.sum()}, şeffaf {faint.sum()}, iğne {needle.sum()} atıldı -> {keep.sum()}")

def write(path, rows, names):
    idx = [col[p] for p in names]
    body = np.ascontiguousarray(rows[:, idx].astype("<f4"))
    h = ["ply", "format binary_little_endian 1.0", f"element vertex {len(body)}"] + [f"property float {p}" for p in names] + ["end_header"]
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_bytes(("\n".join(h) + "\n").encode("ascii") + body.tobytes())
    print(f"yazıldı {path}: {len(body)} Gaussian, {Path(path).stat().st_size / 1048576:.1f} MB")

clean = arr[keep]
write(a.out, clean, props)
if a.mobile:
    imp = op[keep] * np.sort(sc[keep], 1)[:, 1:].prod(1)
    order = np.argsort(-imp)[:a.mobile_max]
    base = [p for p in props if not p.startswith("f_rest")]
    write(a.mobile, clean[np.sort(order)], base)
