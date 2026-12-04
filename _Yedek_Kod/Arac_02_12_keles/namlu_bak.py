# -*- coding: utf-8 -*-
# namlu alevi prefabindaki parcacik sistemleri: ad, cizim bicimi, malzeme (+ golgelendirici, doku), mesh, doku sayfasi (salt okunur).
# python namlu_bak.py <proje kok> <prefab yolu (Assets'e gore)>
import os, re, sys
kok, yol = sys.argv[1], sys.argv[2]
guid_yol = {}
for d, _, fs in os.walk(os.path.join(kok, "Assets")):
    for f in fs:
        if f.endswith(".meta"):
            try:
                t = open(os.path.join(d, f), encoding="utf-8", errors="replace").read(300)
            except Exception:
                continue
            m = re.search(r"guid: ([0-9a-f]{32})", t)
            if m: guid_yol[m.group(1)] = os.path.join(d, f[:-5])[len(kok) + 1:]
metin = open(os.path.join(kok, "Assets", yol), encoding="utf-8", errors="replace").read()
b = {}
for m in re.finditer(r"(?ms)^--- !u!(\d+) &(-?\d+).*?\n(.*?)(?=^--- |\Z)", metin):
    b[m.group(2)] = (m.group(1), m.group(3))
ad = lambda go: re.search(r"m_Name: (.*)", b[go][1]).group(1) if go in b else "?"
for fid, (tip, g) in b.items():
    if tip != "199":
        continue
    go = re.search(r"m_GameObject: \{fileID: (-?\d+)", g).group(1)
    rm = re.search(r"m_RenderMode: (\d+)", g)
    mats = re.findall(r"- \{fileID: \d+, guid: ([0-9a-f]{32})", g.split("m_Materials:")[1].split("m_StaticBatchInfo")[0]) if "m_Materials:" in g else []
    mesh = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}))?", g)
    bilgi = []
    for mg in mats:
        mp = guid_yol.get(mg, mg)
        bilgi.append(mp)
        if mp.endswith(".mat"):
            mt = open(os.path.join(kok, mp), encoding="utf-8", errors="replace").read()
            sh = re.search(r"m_Shader: \{fileID: \d+, guid: ([0-9a-f]{32})", mt)
            bm = re.search(r"_BaseMap:\s*\n\s*m_Texture: \{fileID: \d+(?:, guid: ([0-9a-f]{32}))?", mt)
            mt2 = re.search(r"_MainTex:\s*\n\s*m_Texture: \{fileID: \d+(?:, guid: ([0-9a-f]{32}))?", mt)
            bilgi.append("  shader " + (sh.group(1) if sh else "?") + " BaseMap " + (guid_yol.get(bm.group(1), "-") if bm and bm.group(1) else "-") + " MainTex " + (guid_yol.get(mt2.group(1), "-") if mt2 and mt2.group(1) else "-")
                         + " kw " + " ".join(re.findall(r"- (_[A-Z_]+)", mt.split("m_ValidKeywords:")[1].split("m_InvalidKeywords")[0]) if "m_ValidKeywords:" in mt else []))
    # ayni GameObject'teki ParticleSystem: doku sayfasi modulu
    ps = None
    for f2, (t2, g2) in b.items():
        if t2 == "198" and ("m_GameObject: {fileID: %s}" % go) in g2:
            ps = g2
    sayfa = ""
    if ps:
        u = re.search(r"UVModule:\s*\n\s*serializedVersion: \d+\s*\n\s*enabled: (\d)", ps)
        tx = re.search(r"UVModule:.*?tilesX: (\d+)\s*\n\s*tilesY: (\d+)", ps, re.S)
        sayfa = "UV sayfa %s %sx%s" % (u.group(1) if u else "?", tx.group(1) if tx else "?", tx.group(2) if tx else "?")
    print("== %-12s cizim %s mesh %s %s" % (ad(go), rm.group(1) if rm else "?", (mesh.group(1) + " " + guid_yol.get(mesh.group(2) or "", mesh.group(2) or "")) if mesh else "-", sayfa))
    for x in bilgi: print("     ", x)
