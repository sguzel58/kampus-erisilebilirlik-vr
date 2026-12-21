"""Bina önü (fotoğraf) bölgesi planı: make_plan.py çıktısına fotoğraf yüzeyi, giriş kapısı ölçümü ve içeri geçişi ekler.

Kullanım: python Tools/make_photo_plan.py <BinaOnu klasörü> <Unity proje kökü> [--door-px 228,372]
Kapı genişliği = piksel genişliği / odak × kapı derinliği (görüş alanı ve ölçek varsayımına bağlı tahmin).
"""
import argparse, json, shutil, subprocess, sys
from pathlib import Path
import numpy as np

ap = argparse.ArgumentParser()
ap.add_argument("src", type=Path); ap.add_argument("project", type=Path)
ap.add_argument("--door-px", default="228,372", help="kapı kasasının fotoğraftaki sol,sağ piksel x değerleri")
a = ap.parse_args()
src, proj = a.src, a.project
info = json.loads((src / "photo.json").read_text(encoding="utf-8"))
res = proj / "Assets/CampusAccessibility/Resources"
plan_path = res / "BinaOnuPlan.json"
subprocess.run([sys.executable, "-I", str(proj / "Tools/make_plan.py"), str(src / "points.ply"), str(src / "align.json"), str(plan_path),
                "--splat", "", "--title", "Bina önü • Mühendislik Fakültesi girişi", "--min-op", "0", "--min-hits", "6"], check=True)
plan = json.loads(plan_path.read_text(encoding="utf-8"))
depth = np.fromfile(src / "depth.bin", np.float32).reshape(info["rows"], info["cols"])
door = info["door"]
x0, x1 = map(int, a.door_px.split(","))
g = info["grid"]; pl, pt_ = info.get("padL", 0), info.get("padT", 0)
dz = float(np.median(depth[pt_ + (590 - 40) // g:pt_ + (590 + 40) // g, pl + x0 // g:pl + x1 // g]))
width = (x1 - x0) / info["fx"] * dz
print(f"kapı derinliği {dz:.2f} m, tahmini net açıklık {width:.2f} m")
plan["photo"] = "Photos/giris"
plan["markers"] = [{"id": "K1 • Giriş kapısı", "zone": "Bina önü", "kind": 0,
                    "position": {"x": door["x"], "y": 0, "z": door["z"]},
                    "spawn": {"x": door["x"], "y": 0, "z": door["z"] - 2.5}, "value": round(width, 2)}]
plan["portals"] = [{"position": {"x": door["x"], "y": 0, "z": door["z"] - .6}, "radius": 1.3,
                    "target": "RealCampus", "label": "Binaya giriliyor • Giriş holü ve iç rampa"}]
plan_path.write_text(json.dumps(plan, ensure_ascii=False), encoding="utf-8")
dst = res / "Photos/giris"; dst.mkdir(parents=True, exist_ok=True)
shutil.copy(src / "photo.jpg", dst / "photo.jpg")
shutil.copy(src / "depth.bin", dst / "depth.bytes")
shutil.copy(src / "photo.json", dst / "info.json")
if (src / "ground.jpg").exists(): shutil.copy(src / "ground.jpg", dst / "ground.jpg")
print("yazıldı:", plan_path, dst)
