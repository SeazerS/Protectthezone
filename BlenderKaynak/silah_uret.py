# Silah modelleri: uretim + onizleme + doku pisirme + OBJ. Calistirma:
#   blender -b -P BlenderKaynak/silah_uret.py -- <cikti_klasoru> [silah,silah|hepsi] [onizleme|tam]
# Cikti: <cikti>/<silah>/<parca>.obj, <silah>_Renk/_Normal/_MetalPuruz.png, parcalar.json, onizleme png'leri.
# Unity tarafi: Assets/Editor/SilahModelKurulum.cs (Oyun > Silah > Modelleri kur).
import bpy
import os
import sys
import json

BURASI = os.path.dirname(os.path.abspath(__file__))
if BURASI not in sys.path:
    sys.path.insert(0, BURASI)
import importlib
import silah_lib
import silah_modeller
importlib.reload(silah_lib)
importlib.reload(silah_modeller)
from silah_lib import sahne_temizle, uv_ac, dokulari_pisir, obj_yaz, onizle
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
CIKTI = argv[0] if argv else os.path.join(BURASI, "silah_cikti")
SECIM = argv[1].split(",") if len(argv) > 1 and argv[1] != "hepsi" else list(silah_modeller.SILAHLAR)
MOD = argv[2] if len(argv) > 2 else "tam"
os.makedirs(CIKTI, exist_ok=True)


def dosya_adi(ad):
    return ad.replace(" ", "_").replace("(", "_").replace(")", "_").replace(".", "_") + ".obj"


def uret(ad):
    sahne_temizle()
    tanim = silah_modeller.SILAHLAR[ad]()
    klasor = os.path.join(CIKTI, ad)
    os.makedirs(klasor, exist_ok=True)
    yerel = set(tanim.get("yerel", []))
    yerel_olcek = tanim.get("yerelOlcek", {})
    objeler = [p.obje() for p in tanim["parcalar"]]
    print(ad, ": parcalar", [(o.name, len(o.data.polygons)) for o in objeler])
    uv_ac(objeler, 66.0, 0.004)
    if MOD != "onizleme":
        dokulari_pisir(objeler, tanim["malzemeler"], ad, tanim.get("doku", 2048), klasor)
    bilgi = {"parcalar": {}, "noktalar": {}, "yeniDugumler": tanim.get("yeniDugumler", {}), "bos": tanim.get("bos", []),
             "yerel": sorted(yerel), "kovanAtama": tanim.get("kovanAtama")}
    for o in objeler:
        dosya = dosya_adi(o.name)
        obj_yaz(o, os.path.join(klasor, dosya), yerel_olcek.get(o.name))
        bilgi["parcalar"][o.name] = {"obj": dosya, "yuz": len(o.data.polygons), "yerel": o.name in yerel}
    for nad, p in tanim.get("noktalar", {}).items():
        bilgi["noktalar"][nad] = list(p)
    with open(os.path.join(klasor, "parcalar.json"), "w", encoding="utf-8") as f:
        json.dump(bilgi, f, indent=1, ensure_ascii=False)
    # onizleme: oyuncu gozunden + yandan + capraz (dugum-yerel parcalar haric)
    goz = tanim.get("goz", (-0.071, 1.656, -0.263))
    gozB = silah_modeller.R(*goz)
    gorunen = []
    for o in objeler:
        if o.name in yerel:
            o.hide_render = True
        else:
            gorunen.append(o)
    onizle(gorunen, os.path.join(klasor, ad + "_goz.png"), gozB, gozB + Vector((0.05, 1.0, -0.02)), fov=52.0)
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in gorunen:
        for v in o.data.vertices:
            mn = Vector((min(mn.x, v.co.x), min(mn.y, v.co.y), min(mn.z, v.co.z)))
            mx = Vector((max(mx.x, v.co.x), max(mx.y, v.co.y), max(mx.z, v.co.z)))
    merkez = (mn + mx) / 2
    boy = (mx - mn).length
    onizle(gorunen, os.path.join(klasor, ad + "_yandan.png"), merkez + Vector((-boy * 1.1, 0.0, boy * 0.25)), merkez, fov=40.0)
    onizle(gorunen, os.path.join(klasor, ad + "_capraz.png"), merkez + Vector((boy * 0.8, -boy * 0.7, boy * 0.5)), merkez, fov=40.0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(klasor, ad + ".blend"))


for ad in SECIM:
    uret(ad)
print("silah_uret: bitti", SECIM)
