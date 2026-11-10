# Kara balta: uretim + doku pisirme + OBJ + onizleme. Calistirma:
#   blender -b -P BlenderKaynak/balta_uret.py -- <cikti_klasoru> [tam|onizleme]
# Cikti: <parca>.obj (Blender koordinati), Balta_Renk/_Normal/_MetalPuruz.png, parcalar.json, onizleme png'leri.
# Unity tarafi: Assets/Editor/BaltaKurulum.cs (Oyun > Balta > Kur).
import bpy
import os
import sys
import json
import math

BURASI = os.path.dirname(os.path.abspath(__file__))
if BURASI not in sys.path:
    sys.path.insert(0, BURASI)
import importlib
import silah_lib
import balta_cizgi
import balta_model
importlib.reload(silah_lib)
importlib.reload(balta_cizgi)
importlib.reload(balta_model)
from silah_lib import sahne_temizle, dokulari_pisir, obj_yaz, onizle
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
CIKTI = argv[0] if argv else os.path.join(BURASI, "balta_cikti")
MOD = argv[1] if len(argv) > 1 else "tam"
os.makedirs(CIKTI, exist_ok=True)


def uv_balta(objeler, kafa="Kafa", sap_carpani=0.5, pay=0.004):
    """kafa dokuda daha cok yer alsin (dovme ince): parca parca acip sap tarafini kucultup birlikte paketle."""
    for o in objeler:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=pay, correct_aspect=True, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        if o.name != kafa:
            for d in o.data.uv_layers.active.data:
                d.uv = d.uv * sap_carpani
    bpy.ops.object.select_all(action="DESELECT")
    for o in objeler:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objeler[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    try:
        bpy.ops.uv.pack_islands(margin=pay, rotate=True, scale=True)
    except Exception as e:
        print("pack_islands:", e)
    bpy.ops.object.mode_set(mode="OBJECT")


sahne_temizle()
tanim = balta_model.balta()
objeler = [p.obje() for p in tanim["parcalar"]]
print("balta: parcalar", [(o.name, len(o.data.polygons)) for o in objeler])
uv_balta(objeler)
if MOD != "onizleme":
    dokulari_pisir(objeler, tanim["malzemeler"], "Balta", tanim.get("doku", 2048), CIKTI)
bilgi = {"parcalar": {}, "noktalar": tanim["noktalar"]}
for o in objeler:
    obj_yaz(o, os.path.join(CIKTI, o.name + ".obj"))
    bilgi["parcalar"][o.name] = {"obj": o.name + ".obj", "yuz": len(o.data.polygons)}
with open(os.path.join(CIKTI, "parcalar.json"), "w", encoding="utf-8") as f:
    json.dump(bilgi, f, indent=1, ensure_ascii=False)


def B(x, y, z):
    return Vector((x, z, y))


merkez = B(0.0, 0.18, 0.03)
kafa = B(0.0, 0.40, 0.045)
# onizle'de aci yatay sensore gore kuruluyor: dikey gorus ~27 derece
onizle(objeler, os.path.join(CIKTI, "balta_yan.png"), B(1.35, 0.18, 0.03), merkez, fov=40.0, boy=(720, 1100))
onizle(objeler, os.path.join(CIKTI, "balta_kafa.png"), B(0.46, 0.40, 0.045), kafa, fov=40.0)
onizle(objeler, os.path.join(CIKTI, "balta_kafa_ters.png"), B(-0.46, 0.40, 0.045), kafa, fov=40.0)
onizle(objeler, os.path.join(CIKTI, "balta_capraz.png"), B(0.62, 0.62, 0.72), B(0.0, 0.20, 0.03), fov=40.0, boy=(900, 1100))
onizle(objeler, os.path.join(CIKTI, "balta_agiz.png"), B(0.16, 0.47, 0.46), B(0.0, 0.39, 0.09), fov=40.0)
onizle(objeler, os.path.join(CIKTI, "balta_ust.png"), B(0.10, 0.80, 0.02), B(0.0, 0.40, 0.03), fov=40.0)
onizle(objeler, os.path.join(CIKTI, "balta_sargi.png"), B(0.32, 0.0, 0.12), B(0.0, 0.0, -0.005), fov=40.0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(CIKTI, "balta.blend"))
print("balta_uret: bitti")
