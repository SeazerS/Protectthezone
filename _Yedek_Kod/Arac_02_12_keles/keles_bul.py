# -*- coding: utf-8 -*-
# sahnelerde / prefablarda Ak47 bileseninin alanlari ve silahSesi / sarjorSesi kaynaklarinin klipleri (salt okunur).
# python keles_bul.py <proje kok>
import os, re, sys

kok = sys.argv[1]
AK = "229750e5b7cb13641b82826dd40aa21a"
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


def bloklar(metin):
    parcalar = re.split(r"(?m)^--- !u!(\d+) &(-?\d+).*$", metin)
    sonuc = {}
    for i in range(1, len(parcalar) - 2, 3):
        sonuc[parcalar[i + 1]] = (parcalar[i], parcalar[i + 2])
    return sonuc


for yol in ["Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity", "Assets/Prefab/Weapons/FPS-AK47.prefab", "Assets/Prefab/Weapons/AK-47.prefab"]:
    p = os.path.join(kok, yol)
    if not os.path.isfile(p):
        continue
    metin = open(p, encoding="utf-8", errors="replace").read()
    b = bloklar(metin)
    for fid, (tip, govde) in b.items():
        if tip == "114" and AK in govde:
            print("==", yol, "Ak47 fileID", fid)
            for alan in ["silahSesi", "sarjorSesi", "bosSesi", "dısarıdaAtesSıklıgı", "power", "menzil", "sarjorMermi"]:
                m = re.search(r"(?m)^  " + re.escape(alan) + r": (.*)$", govde)
                if m:
                    print("  ", alan, "=", m.group(1).strip())
                    r = re.search(r"fileID: (-?\d+)", m.group(1))
                    if r and r.group(1) in b and b[r.group(1)][0] == "82":
                        kaynak = b[r.group(1)][1]
                        k = re.search(r"m_audioClip: \{fileID: \d+, guid: ([0-9a-f]{32})", kaynak)
                        v = re.search(r"(?m)^  m_Volume: (.*)$", kaynak)
                        pt = re.search(r"(?m)^  m_Pitch: (.*)$", kaynak)
                        sb = re.search(r"(?m)^    serializedVersion: 2\s*\n\s*minScalar", kaynak)
                        print("      klip:", guid_yol.get(k.group(1), k.group(1)) if k else None, "ses", v.group(1) if v else "?", "perde", pt.group(1) if pt else "?")
            m = re.search(r"(?ms)^  tepme:\n(.*?)^  \w", govde)
            if m:
                print("   tepme blogu:", " ".join(l.strip() for l in m.group(1).splitlines())[:600])
