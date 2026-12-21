"""Hizalanmış COLMAP modelinin üstten (x-z) ve yandan (z-y) görünümünü PNG olarak çizer.
Kullanım: python Tools/plot_scene.py <model klasörü> <çıktı.png>"""
import sys, cv2, numpy as np, pycolmap as pc

rec = pc.Reconstruction(sys.argv[1])
P = np.array([p.xyz for p in rec.points3D.values()])
C = np.array([i.projection_center() for i in sorted(rec.images.values(), key=lambda i: i.name)])
P[:, 2] *= -1; C[:, 2] *= -1     # Unity düzeni
lo = np.percentile(np.vstack([P, C]), 1, axis=0) - .5
hi = np.percentile(np.vstack([P, C]), 99, axis=0) + .5
px = 60  # piksel / metre
def view(ax_u, ax_v, flip_v):
    w = int((hi[ax_u] - lo[ax_u]) * px); h = int((hi[ax_v] - lo[ax_v]) * px)
    img = np.full((h, w, 3), 255, np.uint8)
    def uv(q):
        u = ((q[:, ax_u] - lo[ax_u]) * px).astype(int)
        v = ((q[:, ax_v] - lo[ax_v]) * px).astype(int)
        return u, (h - 1 - v) if flip_v else v
    u, v = uv(P); ok = (u >= 0) & (u < w) & (v >= 0) & (v < h)
    img[v[ok], u[ok]] = (120, 120, 120)
    u, v = uv(C)
    for i in range(len(C)):
        cv2.circle(img, (int(u[i]), int(v[i])), 3, (0, int(255 * i / len(C)), 255 - int(255 * i / len(C))), -1)
    for m in range(int(lo[ax_u]), int(hi[ax_u]) + 1):  # metre ızgarası
        x = int((m - lo[ax_u]) * px); cv2.line(img, (x, 0), (x, 6), (0, 0, 0), 1)
    for m in range(int(lo[ax_v]), int(hi[ax_v]) + 1):
        y = int((m - lo[ax_v]) * px); y = h - 1 - y if flip_v else y; cv2.line(img, (0, y), (6, y), (0, 0, 0), 1)
    return img
top = view(0, 2, True)      # üstten: x sağa, z yukarı
side = view(2, 1, True)     # yandan: z sağa, y yukarı
W = max(top.shape[1], side.shape[1])
pad = lambda im: cv2.copyMakeBorder(im, 0, 10, 0, W - im.shape[1], cv2.BORDER_CONSTANT, value=(255, 255, 255))
cv2.imwrite(sys.argv[2], np.vstack([pad(top), pad(side)]))
print("y aralığı (zemin=0):", np.percentile(P[:, 1], [2, 50, 98]).round(2), "kamera y:", C[:, 1].min().round(2), C[:, 1].max().round(2))
