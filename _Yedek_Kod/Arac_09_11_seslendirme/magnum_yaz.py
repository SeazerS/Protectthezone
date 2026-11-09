# Magnum.prefab: tepme / vurus bloklari, kafa carpani, atis araligi (09.11 el topu hissi). Kullanim: python -I magnum_yaz.py <prefab>
import re, sys
p = sys.argv[1]
t = open(p, encoding="utf-8").read()
nl = "\r\n" if "\r\n" in t else "\n"

def blok(ad, degerler):
    global t
    i = t.index(nl + "  " + ad + ":" + nl)
    j = t.index(nl + "  ", i + len(nl) + 1)
    # blok: "  ad:" satirindan sonraki 4 bosluklu satirlar
    k = i + len(nl)
    satirlar = []
    for s in t[k:].split(nl):
        if s.startswith("  " + ad + ":"): satirlar.append(s); continue
        if not s.startswith("    "): break
        satirlar.append(s)
    eski = nl.join(satirlar)
    yeni = []
    for s in satirlar:
        m = re.match(r"^(    )(\w+): (.*)$", s)
        if m and m.group(2) in degerler:
            yeni.append("%s%s: %s" % (m.group(1), m.group(2), degerler[m.group(2)]))
        else: yeni.append(s)
    t = t.replace(eski, nl.join(yeni), 1)
    print(ad, "guncellendi:", ", ".join("%s=%s" % kv for kv in degerler.items()))

blok("tepme", {"dikey": "3.4", "darbe": "1.25", "darbeYatma": "1.2", "fovVurus": "2.4", "konumVurus": "0.028", "sarsinti": "0.12",
               "geri": "0.045", "aci": "11", "yatma": "2.6", "oturmaSuresi": "0.36"})
blok("vurus", {"savrulma": "20", "kafaSavrulma": "22", "itme": "0.3", "olumItmesi": "0.85", "olumSavrulma": "28", "sendeleme": "0.3",
               "donma": "0.06", "kafaDurdurma": "0.05", "isaretAgirligi": "0.9"})
t, n1 = re.subn(r"(?m)^  kafaCarpani: 2$", "  kafaCarpani: 3", t)
t, n2 = re.subn(r'(?m)^  "d\\u0131sar\\u0131daAtesS\\u0131kl\\u0131g\\u0131": 0\.7$', r'  "d\\u0131sar\\u0131daAtesS\\u0131kl\\u0131g\\u0131": 0.55', t)
print("kafaCarpani", n1, "atis araligi", n2)
open(p, "w", encoding="utf-8", newline="").write(t)
