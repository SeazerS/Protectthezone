# 07.12: kuyruk sonucunu tabanla karsilastirir. Her test icin HATA / BULGU / ISTISNA satirlari (kare / zaman / sayilar # yapilir) tabandakiyle
# eslestirilir; YENI cikanlar (tabanda olmayan) ve KAYBOLANLAR yazilir. python taban_fark.py <yeni kok> <taban kok> [<taban kok2> ...]
import os, re, sys

def satirlar(klasor):
    p = os.path.join(klasor, "sonuc.txt")
    if not os.path.exists(p):
        txt = [f for f in sorted(os.listdir(klasor)) if f.endswith(".txt") and f != "log.txt"] if os.path.isdir(klasor) else []
        if not txt:
            return None
        p = os.path.join(klasor, txt[0])
    out = []
    for s in open(p, encoding="utf-8", errors="replace"):
        if re.search(r"\bHATA\b|BULGU|ISTISNA|yuklenmedi", s) and "BITTI" not in s:
            n = re.sub(r"^\s*\[[^\]]*\]\s*", "", s.strip())
            n = re.sub(r"-?\d+([.,]\d+)?", "#", n)
            out.append(n)
    return out

def main():
    yeni = sys.argv[1]
    tabanlar = sys.argv[2:]
    for ad in sorted(os.listdir(yeni)):
        d = os.path.join(yeni, ad)
        if not os.path.isdir(d) or ad.startswith("_"):
            continue
        y = satirlar(d)
        if y is None:
            print(f"{ad}: SONUC YOK")
            continue
        taban = None
        for t in tabanlar:
            if os.path.isdir(os.path.join(t, ad)):
                taban = satirlar(os.path.join(t, ad))
                if taban is not None:
                    break
        if taban is None:
            if y:
                print(f"{ad}: TABAN YOK, {len(y)} hata satiri:")
                for s in y[:12]:
                    print("    + " + s[:170])
            continue
        ys, ts = set(y), set(taban)
        yeni_s = [s for s in dict.fromkeys(y) if s not in ts]
        kayip = [s for s in dict.fromkeys(taban) if s not in ys]
        if yeni_s or kayip:
            print(f"{ad}: yeni {len(yeni_s)} / kaybolan {len(kayip)} (simdi {len(y)}, taban {len(taban)})")
            for s in yeni_s[:12]:
                print("    + " + s[:170])
            for s in kayip[:6]:
                print("    - " + s[:170])

main()
