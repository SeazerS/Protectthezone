import random, sim9 as S, tablo_24_11 as T
# kaybedilen tek seferlik oyunlarda kayip aninda kaynaklar (dalga, keles, pompali, magnum, sniper, kit, bomba) ve bar
def bak(h, sev, b, n=60):
    tablo = T.KARANTINA if h == "karantina" else T.SEHIR
    rnd = random.Random(11); kay = []; kaz = 0
    for _ in range(n):
        o = S.Oyun(h, tablo, sev, b, rnd); ok = True
        for wi in range(len(tablo)):
            r, t = o.dalga(wi)
            if not r:
                ok = False; kay.append((wi + 1, round(o.mermi['ak']), round(o.mermi['pompali']), round(o.mermi['magnum']), round(o.mermi['sniper']), o.kit, o.bomba, round(o.bar, 2))); break
        kaz += ok
    print(f"{h} {sev} b{b}: zafer %{100*kaz/n:.0f}; kayiplar (dalga, ak, pom, mag, sni, kit, bomba, bar):")
    bos = sum(1 for k in kay if k[1] < 15)
    print(f"   keles bitmis kayip {bos}/{len(kay)}; ornekler {kay[:8]}")
bak("karantina", "ZOR", 1.3); bak("karantina", "ZOR", 1.5); bak("karantina", "ORTA", 1.0); bak("sehir", "ZOR", 1.2); bak("sehir", "ZOR", 1.3)
