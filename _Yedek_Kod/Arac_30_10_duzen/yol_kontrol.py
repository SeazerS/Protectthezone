"""Kod / veri dosyalarindaki "Assets/..." yol metinleri diskte var mi? Kullanim: python yol_kontrol.py <proje_koku>"""
import os, re, sys

kok = sys.argv[1]
A = os.path.join(kok, "Assets")
lit = re.compile(r'"(Assets/[^"\n]*)"')
yok = []
sayi = 0
for d, _, dosyalar in os.walk(A):
    # ucuncu taraf paketler (kendi yol metinleri) taranmaz
    rel = os.path.relpath(d, A).replace("\\", "/")
    ust = rel.split("/")[0]
    if ust not in ("Editor", "Script"):
        continue
    for f in dosyalar:
        if not f.endswith(".cs"):
            continue
        yol = os.path.join(d, f)
        metin = open(yol, encoding="utf-8", errors="ignore").read()
        for m in lit.finditer(metin):
            p = m.group(1)
            sayi += 1
            # birlestirilen yollar ("Assets/Audio/Uretilen/" + ad + ".wav") icin en uzun var olan ust klasore bak
            hedef = p.rstrip("/")
            tam = os.path.join(kok, hedef.replace("/", os.sep))
            if os.path.exists(tam):
                continue
            ust_dizin = os.path.dirname(tam)
            if p.endswith("/") or "{" in p:
                if os.path.isdir(ust_dizin) or os.path.isdir(tam):
                    continue
            yok.append("%s: %s" % (os.path.relpath(yol, kok).replace("\\", "/"), p))
print("taranan yol metni:", sayi, " bulunamayan:", len(yok))
for y in sorted(set(yok)):
    print("  YOK", y)

# json
js = os.path.join(A, "Editor", "Harita", "kurulum.json")
if os.path.exists(js):
    m = open(js, encoding="utf-8").read()
    jy = set(re.findall(r'"(Assets/[^"]+)"', m))
    eksik = [p for p in jy if not os.path.exists(os.path.join(kok, p.replace("/", os.sep)))]
    print("kurulum.json yol:", len(jy), " bulunamayan:", len(eksik))
    for e in eksik[:20]:
        print("  YOK", e)
