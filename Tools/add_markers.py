"""Bölge planına görüntüden ölçülmüş noktaları ekler (Tools/pick_point.py ile bulunan konumlar).

Kullanım: python Tools/add_markers.py <Plan.json> "<id>|<tür>|x,y,z|<değer>" ...
tür: kapi, koridor, esik, merdiven, rampa, dugme, kol, manevra, sira
Düğme/kol için değer verilmezse zeminden yükseklik (y - plan zemini) kullanılır.
"""
import json, sys
from pathlib import Path
kinds = {"kapi": 0, "koridor": 1, "esik": 2, "merdiven": 3, "rampa": 4, "dugme": 5, "kol": 6, "manevra": 7, "sira": 8}
path = Path(sys.argv[1]); plan = json.loads(path.read_text(encoding="utf-8"))
floor = plan["spawn"]["y"]; zone = plan.get("title", "")
plan.setdefault("markers", [])
for spec in sys.argv[2:]:
    mid, kind, xyz, *val = spec.split("|")
    x, y, z = map(float, xyz.split(","))
    k = kinds[kind]
    value = float(val[0]) if val and val[0] else round(y - floor, 2)
    plan["markers"] = [m for m in plan["markers"] if m["id"] != mid]
    plan["markers"].append({"id": mid, "zone": zone, "kind": k, "position": {"x": x, "y": y, "z": z},
                            "spawn": {"x": x, "y": floor, "z": z - 1.2}, "value": value})
    print(f"eklendi: {mid} ({kind}) değer {value}")
path.write_text(json.dumps(plan, ensure_ascii=False), encoding="utf-8")
