# -*- coding: utf-8 -*-
# FPS-AK47 prefabinin sahne ornegindeki degisiklikler (m_Modifications): ses kaynaklari, ates sikligi, tepme; kaynaklarin klipleri.
# python keles_bul2.py <proje kok>
import os, re, sys

kok = sys.argv[1]
guid_yol = {}
for d, _, fs in os.walk(os.path.join(kok, "Assets")):
    for f in fs:
        if f.endswith(".meta"):
            try:
                t = open(os.path.join(d, f), encoding="utf-8", errors="replace").read(400)
            except Exception:
                continue
            m = re.search(r"guid: ([0-9a-f]{32})", t)
            if m:
                guid_yol[m.group(1)] = os.path.join(d, f[:-5])[len(kok) + 1:]
pre = None
for g, y in guid_yol.items():
    if y.replace("\\", "/").endswith("Prefab/Weapons/FPS-AK47.prefab"):
        pre = g
print("FPS-AK47 guid", pre)
# prefabin kendi AudioSource'lari: fileID -> klip
pmetin = open(os.path.join(kok, "Assets/Prefab/Weapons/FPS-AK47.prefab"), encoding="utf-8", errors="replace").read()
pb = {}
for m in re.finditer(r"(?ms)^--- !u!(\d+) &(-?\d+).*?\n(.*?)(?=^--- |\Z)", pmetin):
    pb[m.group(2)] = (m.group(1), m.group(3))
for fid, (tip, govde) in pb.items():
    if tip == "82":
        k = re.search(r"m_audioClip: \{fileID: \d+, guid: ([0-9a-f]{32})", govde)
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)", govde)
        ad = ""
        if go and go.group(1) in pb:
            a = re.search(r"m_Name: (.*)", pb[go.group(1)][1]); ad = a.group(1) if a else ""
        v = re.search(r"(?m)^  m_Volume: (.*)$", govde); pt = re.search(r"(?m)^  m_Pitch: (.*)$", govde)
        print("prefab AudioSource", fid, ad, "->", guid_yol.get(k.group(1), "?") if k else None, "ses", v.group(1) if v else "?", "perde", pt.group(1) if pt else "?")

for sahne in ["Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity"]:
    metin = open(os.path.join(kok, sahne), encoding="utf-8", errors="replace").read()
    for m in re.finditer(r"(?ms)^--- !u!1001 &(-?\d+).*?\n(.*?)(?=^--- |\Z)", metin):
        govde = m.group(2)
        if pre and pre in govde.split("m_SourcePrefab")[-1]:
            print("==", sahne, "PrefabInstance", m.group(1))
            for mm in re.finditer(r"(?ms)- target: \{fileID: (-?\d+), guid: [0-9a-f]+, type: 3\}\s*\n\s*propertyPath: (.*?)\n\s*value: (.*?)\n\s*objectReference: (.*?)\n", govde):
                pp = mm.group(2)
                if re.search(r"(?i)sesi|clip|Volume|Pitch|Siklig|tepme|power|menzil|dagilma|spread|Spread", pp):
                    ref = mm.group(4)
                    rg = re.search(r"guid: ([0-9a-f]{32})", ref)
                    print("   ", mm.group(1), pp, "=", mm.group(3), ref if not rg else guid_yol.get(rg.group(1), ref))
