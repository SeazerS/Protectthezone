# denge_sim2.py -> denge_sim3.py: 31.10 kurallari (kit %15-20, kismi onarim, dev bombasi 800, yanki yaklasik modeli)
import sys, io

kaynak = io.open(sys.argv[1], encoding="utf-8").read()


def degistir(eski, yeni):
    global kaynak
    n = kaynak.count(eski)
    if n != 1:
        raise SystemExit("eslesme %d: %r" % (n, eski[:60]))
    kaynak = kaynak.replace(eski, yeni)


degistir("BOMBA_BOSS = 800.0\n", "BOMBA_BOSS = 800.0\nBOMBA_DEV = 800.0\nYANKI_GUC = 0.35\nYANKI_ISABET = 0.5\nONARIM = (0.10, 0.20, 0.5)\n")
degistir("def dalga(ai, a, H, O, rnd, mermi, sarjor, bomba, kit, t0):",
         "def dalga(ai, a, H, O, rnd, mermi, sarjor, bomba, kit, t0, bar0=1.0, yanki=None):")
degistir("    bar = 1.0\n    t = 0.0\n", "    bar = bar0\n    t = 0.0\n    yankiBirikim = 0.0\n")
degistir("                        if z.tur == 'Boss': z.can -= BOMBA_BOSS\n                        else: z.can = -1",
         "                        if z.tur == 'Boss': z.can -= BOMBA_BOSS\n                        elif z.tur == 'Pump': z.can -= BOMBA_DEV\n                        else: z.can = -1")
# yanki: onceki dalganin mermileri ayni hizla, %35 hasarla, en yakin gorunen zombiye
degistir("        zombiler = [z for z in zombiler if z.can > 0]\n        enDusukBar = min(enDusukBar, bar)\n",
         "        if yanki and t <= yanki['sure']:\n"
         "            yankiBirikim += yanki['oran'] * DT\n"
         "            while yankiBirikim >= 1.0:\n"
         "                yankiBirikim -= 1.0\n"
         "                gor = [z for z in zombiler if z.intro <= 0 and z.mesafe < H['gorus'] and z.can > 0]\n"
         "                if gor and rnd.random() < YANKI_ISABET:\n"
         "                    zz = min(gor, key=lambda q: q.mesafe); zz.can -= yanki['hasar']\n"
         "                    if zz.can <= 0: oldurme += 1\n"
         "        zombiler = [z for z in zombiler if z.can > 0]\n        enDusukBar = min(enDusukBar, bar)\n")
degistir("""    rapor = []
    toplamDeneme = 0
    for ai, a in enumerate(tablo):
        deneme = 0
        while True:
            deneme += 1; toplamDeneme += 1
            if deneme > 1:
                # RestartGame: kaynaklar sifirlanir
                mermi = dict(BASLANGIC); sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
                bomba = BASLANGIC_BOMBA; kit = BASLANGIC_SAGLIK
            sonuc = dalga(ai, a, H, O, rnd, mermi, sarjor, bomba, kit, t)""",
"""    rapor = []
    toplamDeneme = 0
    bar = 1.0; yanki = None
    for ai, a in enumerate(tablo):
        deneme = 0
        while True:
            deneme += 1; toplamDeneme += 1
            if deneme > 1:
                # RestartGame: kaynaklar sifirlanir, cubuk dolu
                mermi = dict(BASLANGIC); sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
                bomba = BASLANGIC_BOMBA; kit = BASLANGIC_SAGLIK; bar = 1.0
            sonuc = dalga(ai, a, H, O, rnd, mermi, sarjor, bomba, kit, t, bar, yanki if YANKI_GUC > 0 else None)""")
degistir("""            if sonuc['gecti']:
                break""",
"""            if sonuc['gecti']:
                b = sonuc['bar']; bar = min(1.0, b + (ONARIM[1] if b < ONARIM[2] else ONARIM[0]))
                mermiSay = sum(n * (SILAH[w].get('sacma', 1)) for w, n in sonuc['harcanan'].items())
                if mermiSay > 0:
                    ort = sum(n * SILAH[w].get('sacma', 1) * SILAH[w]['hasar'] for w, n in sonuc['harcanan'].items()) / mermiSay
                    yanki = dict(sure=sonuc['sure'], oran=mermiSay / max(1.0, sonuc['sure']), hasar=YANKI_GUC * ort)
                break""")
io.open(sys.argv[2], "w", encoding="utf-8").write(kaynak)
print("yazildi", sys.argv[2])
