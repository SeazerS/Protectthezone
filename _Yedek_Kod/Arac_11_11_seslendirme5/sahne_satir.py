# sahne yaml: bir bilesenin GameObject'i + ebeveyn zinciri + kardesleri. python -I sahne_satir.py <sahne> <bilesen fileID>
import re, sys
yol, bid = sys.argv[1], sys.argv[2]
t = open(yol, encoding="utf-8").read()
bloklar = re.split(r"(?m)^--- !u!(\d+) &(\d+)(?: stripped)?\n", t)
nesne = {}
for i in range(1, len(bloklar) - 2, 3):
    nesne[bloklar[i + 1]] = (bloklar[i], bloklar[i + 2])
def alan(g, ad):
    m = re.search(r"(?m)^\s*" + ad + r": (.*)$", g)
    return m.group(1).strip() if m else None
def go_adi(go):
    return alan(nesne[go][1], "m_Name") if go in nesne else "?"
def tr_of(go):
    for k, (tip, g) in nesne.items():
        if tip in ("4", "224") and alan(g, "m_GameObject") == "{fileID: %s}" % go: return k
def bilesenler(go):
    g = nesne[go][1]
    return re.findall(r"component: \{fileID: (\d+)\}", g)
bil = nesne[bid][1]
go = re.search(r"fileID: (\d+)", alan(bil, "m_GameObject")).group(1)
def yaz(go, girinti=0):
    tr = tr_of(go)
    g = nesne[tr][1] if tr else ""
    ek = ""
    if nesne[tr][0] == "224":
        ek = "pos %s size %s anchor %s-%s pivot %s" % (alan(g, "m_AnchoredPosition"), alan(g, "m_SizeDelta"), alan(g, "m_AnchorMin"), alan(g, "m_AnchorMax"), alan(g, "m_Pivot"))
    tipler = []
    for c in bilesenler(go):
        tip = nesne[c][0]
        s = alan(nesne[c][1], "m_Script")
        tipler.append(tip + (":" + s.split("guid: ")[1][:6] if s and "guid:" in s else ""))
    print("  " * girinti + "%s [%s] %s | %s" % (go_adi(go), go, ek, " ".join(tipler)))
    return tr
# ebeveyn zinciri
zincir = []
g = go
for _ in range(4):
    tr = tr_of(g)
    baba = alan(nesne[tr][1], "m_Father")
    b = re.search(r"fileID: (\d+)", baba).group(1)
    if b == "0": break
    g = re.search(r"fileID: (\d+)", alan(nesne[b][1], "m_GameObject")).group(1)
    zincir.append(g)
print("ZINCIR (yukari):", [go_adi(x) + "[" + x + "]" for x in zincir])
# ilk ebeveynin cocuklari (satir kardesleri) ve secili satirin alt agaci
def agac(go, d=0, maks=3):
    tr = yaz(go, d)
    if d >= maks: return
    kids = re.findall(r"- \{fileID: (\d+)\}", re.search(r"m_Children:\n((?:\s*- \{fileID: \d+\}\n?)*)", nesne[tr][1]).group(1)) if tr else []
    for k in kids:
        if k in nesne:
            kg = re.search(r"fileID: (\d+)", alan(nesne[k][1], "m_GameObject")).group(1)
            agac(kg, d + 1, maks)
satir = zincir[0] if zincir else go
print("--- toggle satiri alt agaci")
pass
print("--- panel (", go_adi(zincir[1]) if len(zincir) > 1 else "?", ") cocuklari")
if len(zincir) > 1:
    tr = tr_of(zincir[1]); yaz(zincir[1], 0)
    kids = re.findall(r"- \{fileID: (\d+)\}", re.search(r"m_Children:\n((?:\s*- \{fileID: \d+\}\n?)*)", nesne[tr][1]).group(1))
    for k in kids:
        kg = re.search(r"fileID: (\d+)", alan(nesne[k][1], "m_GameObject")).group(1)
        yaz(kg, 1)

