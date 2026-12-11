# 07.12: ayni boyutlu iki build dosyasinin farkli baytlarini parcalara ayirir: parca sayisi, en uzun parca, parca boylari dagilimi, ilk ornekler
# (eski / yeni 8 bayt, little-endian int64 olarak). Kucuk (<= 8 bayt) dagınık parcalar = PPtr (dosya ici nesne kimligi) kaymasi; uzun
# parca = gercek veri farki. python bayt_fark.py <test oyun klasoru> <yayin oyun klasoru> <Data icindeki dosya> [...]
import os, sys, struct, collections

def veri(klasor):
    return [os.path.join(klasor, d) for d in os.listdir(klasor) if d.endswith("_Data")][0]

t_kok, y_kok = veri(sys.argv[1]), veri(sys.argv[2])
for ad in sys.argv[3:]:
    a = open(os.path.join(t_kok, ad), "rb").read()
    b = open(os.path.join(y_kok, ad), "rb").read()
    if len(a) != len(b):
        print(f"{ad}: BOYUT FARKLI {len(a)} / {len(b)}")
        continue
    parcalar = []
    i, n = 0, len(a)
    while i < n:
        if a[i] != b[i]:
            j = i
            while j < n and (a[j] != b[j] or (j + 1 < n and a[j + 1] != b[j + 1]) or (j + 2 < n and a[j + 2] != b[j + 2])):
                j += 1
            parcalar.append((i, j - i))
            i = j
        else:
            i += 1
    boy = collections.Counter(min(l, 64) for _, l in parcalar)
    fark_bayt = sum(1 for x, y in zip(a, b) if x != y)
    en = max((l for _, l in parcalar), default=0)
    print(f"{ad}: {len(a)} bayt, farkli bayt {fark_bayt}, parca {len(parcalar)}, en uzun parca {en} bayt, boy dagilimi {dict(sorted(boy.items()))}")
    for o, l in parcalar[:4]:
        s = o - (o % 4)
        ea = struct.unpack_from("<q", a, s)[0] if s + 8 <= n else None
        eb = struct.unpack_from("<q", b, s)[0] if s + 8 <= n else None
        print(f"     @{o}: {l} bayt  test int64={ea}  yayin int64={eb}  fark={None if ea is None else eb - ea}")
