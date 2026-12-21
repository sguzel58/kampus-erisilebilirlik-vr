"""Videodan SfM/3DGS için keskin kareler seçer.

Kullanım:
  python Tools/extract_frames.py <video> <hedef/images> --fps 3 [--start 0 --end 20] [--prefix v0]
Her 1/fps saniyelik pencerede Laplace varyansı en yüksek (en az bulanık) kare yazılır.
"""
import argparse, os, cv2

p = argparse.ArgumentParser()
p.add_argument("video"); p.add_argument("out")
p.add_argument("--fps", type=float, default=3)
p.add_argument("--start", type=float, default=0)
p.add_argument("--end", type=float, default=1e9)
p.add_argument("--prefix", default="f")
p.add_argument("--min-sharp", type=float, default=0, help="bu değerin altındaki pencereleri atla")
a = p.parse_args()
os.makedirs(a.out, exist_ok=True)
cap = cv2.VideoCapture(a.video)
rate = cap.get(cv2.CAP_PROP_FPS)
win = max(1, round(rate / a.fps))
best, best_score, idx, written, skipped = None, -1, 0, 0, 0
while True:
    ok, f = cap.read()
    if not ok: break
    t = idx / rate; idx += 1
    if t < a.start: continue
    if t > a.end: break
    g = cv2.cvtColor(cv2.resize(f, None, fx=.5, fy=.5), cv2.COLOR_BGR2GRAY)
    s = cv2.Laplacian(g, cv2.CV_64F).var()
    if s > best_score: best, best_score, best_t = f, s, t
    if idx % win == 0 and best is not None:
        if best_score >= a.min_sharp:
            cv2.imwrite(os.path.join(a.out, f"{a.prefix}_{best_t:07.2f}.jpg"), best, [cv2.IMWRITE_JPEG_QUALITY, 97])
            written += 1
        else: skipped += 1
        best, best_score = None, -1
print(f"{written} kare yazıldı, {skipped} bulanık pencere atlandı, kaynak {rate:.2f} fps")
