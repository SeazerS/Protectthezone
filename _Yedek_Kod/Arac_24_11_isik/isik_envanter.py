# Sahne / prefab YAML'indeki isiklar (tur, renk, yogunluk, menzil, golge, aci, nesne adi, ust nesne) + RenderSettings (sis, ortam, gokyuzu).
# python -I isik_envanter.py <kok> <dosya> [-ozet]
import sys, os, re, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
kok, dosya = sys.argv[1], sys.argv[2]
ozet = "-ozet" in sys.argv
t = open(os.path.join(kok, dosya), encoding="utf-8", errors="replace").read()
bl = {}
for m in re.finditer(r"--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=\n--- !u!|\Z)", t, re.S):
    bl[m.group(2)] = (m.group(1), m.group(4))
go_ad, go_father, tr_go = {}, {}, {}
for k, (tur, g) in bl.items():
    if tur == "1":
        m = re.search(r"m_Name: (.*)", g); go_ad[k] = m.group(1) if m else "?"
    if tur == "4":
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", g)
        fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", g)
        if go: tr_go[k] = go.group(1); go_father[go.group(1)] = fa.group(1) if fa else "0"
def ust(goid):
    f = go_father.get(goid, "0")
    return go_ad.get(tr_go.get(f, ""), "-") if f != "0" else "-"
TUR = {"0": "Spot", "1": "Directional", "2": "Point", "3": "Area"}
satirlar = []
for k, (tur, g) in bl.items():
    if tur == "108":
        gom = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", g)
        if not gom: continue
        go = gom.group(1)
        d = lambda ad, vars=g: (re.search(ad + r": ([^\n]+)", vars).group(1) if re.search(ad + r": ([^\n]+)", vars) else "?")
        renk = re.search(r"m_Color: \{r: ([^,]+), g: ([^,]+), b: ([^,]+)", g)
        r = tuple(round(float(x), 2) for x in renk.groups()) if renk else "?"
        aktif = re.search(r"m_Enabled: (\d)", g).group(1)
        gm = re.search(r"m_Shadows:\s*\n\s*m_Type: (\d)", g)
        golge = {"0": "yok", "1": "sert", "2": "yumusak"}.get(gm.group(1), gm.group(1)) if gm else "?"
        mode = d("m_Lightmapping")
        satirlar.append((TUR.get(d("m_Type"), d("m_Type")), go_ad.get(go, "?"), ust(go), r, float(d("m_Intensity")), float(d("m_Range")), float(d("m_SpotAngle")), golge, mode, aktif))
satirlar.sort(key=lambda s: (s[0], -s[4]))
if not ozet:
    for s in satirlar:
        print(f"{s[0]:11s} {s[1][:28]:28s} ust {s[2][:22]:22s} renk {s[3]} yog {s[4]:.2f} menzil {s[5]:.1f} aci {s[6]:.0f} golge {s[7]} lm {s[8]} aktif {s[9]}")
from collections import Counter
c = Counter((s[0], s[7], s[9]) for s in satirlar)
print("TOPLAM", len(satirlar), dict(c))
rs = re.search(r"--- !u!104 &\d+\nRenderSettings:(.*?)(?=\n--- !u!)", t, re.S)
if rs:
    g = rs.group(1)
    for ad in ["m_Fog", "m_FogColor", "m_FogMode", "m_FogDensity", "m_LinearFogStart", "m_LinearFogEnd", "m_AmbientSkyColor", "m_AmbientEquatorColor", "m_AmbientGroundColor", "m_AmbientIntensity", "m_AmbientMode", "m_SkyboxMaterial", "m_Sun", "m_HaloStrength", "m_FlareStrength"]:
        m = re.search(ad + r": ([^\n]+)", g)
        if m: print("RS", ad, m.group(1))
# post-process Volume bilesenleri (URP Volume script guid'i degisken; alan adlarindan taniyalim)
for k, (tur, g) in bl.items():
    if tur == "114" and "sharedProfile:" in g:
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", g).group(1)
        prof = re.search(r"sharedProfile: \{fileID: \d+, guid: (\w+)", g)
        print("VOLUME", go_ad.get(go, "?"), "profil", prof.group(1) if prof else "?", "global", re.search(r"isGlobal: (\d)", g).group(1) if "isGlobal" in g else "?", "weight", re.search(r"weight: ([^\n]+)", g).group(1) if "weight:" in g else "?")
