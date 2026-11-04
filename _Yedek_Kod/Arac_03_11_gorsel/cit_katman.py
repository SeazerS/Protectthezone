import re, sys, hashlib

# Karantina tel citleri + arkalarindaki gorunmez sinir: Ignore Raycast (2) katmanina; mermi gecer, oyuncu/zombi gecemez
yol = sys.argv[1]
yaz = len(sys.argv) > 2 and sys.argv[2] == "yaz"
KOKLER = {"Cit_KontrolBati", "Cit_KontrolDogu", "Cit_AraDogu_Guney", "Cit_AraDogu_Kuzey", "Cit_DusmusKanat",
          "Sinir_AraDogu_Guney", "Sinir_AraDogu_Kuzey"}

ham = open(yol, "rb").read()
print("md5 once", hashlib.md5(ham).hexdigest())
metin = ham.decode("utf-8")
parcalar = re.split(r"(?=^--- !u!)", metin, flags=re.M)
belge = {}
for i, p in enumerate(parcalar):
    m = re.match(r"--- !u!(\d+) &(-?\d+)", p)
    if m:
        belge[m.group(2)] = (int(m.group(1)), i)

go_ad, go_tr, tr_go, tr_cocuk = {}, {}, {}, {}
for fid, (tur, i) in belge.items():
    p = parcalar[i]
    if tur == 1:
        a = re.search(r"^  m_Name: (.*)$", p, re.M)
        go_ad[fid] = a.group(1).strip() if a else ""
        c = re.search(r"^  - component: \{fileID: (-?\d+)\}", p, re.M)
        if c: go_tr[fid] = c.group(1)
    elif tur == 4:
        g = re.search(r"^  m_GameObject: \{fileID: (-?\d+)\}", p, re.M)
        if g: tr_go[fid] = g.group(1)
        blok = re.search(r"^  m_Children:\n((?:  - \{fileID: -?\d+\}\n)*)", p.replace("\r\n", "\n"), re.M)
        tr_cocuk[fid] = re.findall(r"fileID: (-?\d+)", blok.group(1)) if blok else []

kokler = [g for g, ad in go_ad.items() if ad in KOKLER]
print("kok", len(kokler), sorted(go_ad[g] for g in kokler))
secilen = set()
sira = [go_tr[g] for g in kokler if g in go_tr]
while sira:
    t = sira.pop()
    g = tr_go.get(t)
    if g is None or g in secilen: continue
    secilen.add(g)
    sira.extend(tr_cocuk.get(t, []))

degisen = 0
for g in secilen:
    i = belge[g][1]
    p = parcalar[i]
    yeni, n = re.subn(r"^  m_Layer: \d+", "  m_Layer: 2", p, count=1, flags=re.M)
    if n and yeni != p:
        parcalar[i] = yeni
        degisen += 1
print("nesne", len(secilen), "degisen", degisen)
if yaz:
    cikti = "".join(parcalar).encode("utf-8")
    open(yol, "wb").write(cikti)
    print("md5 sonra", hashlib.md5(cikti).hexdigest())
