# 23.11 zorluk turu: Assets\Data\Stage_1..5 ve Sehir_1..6 varliklarindan sim8 tablolari uretir (sim8'deki elle yazilmis tablolar
# eskiyebiliyor; 20.11 Sehir degerleri sim8'de "N paketi" olarak duruyordu). Turler prefab GUID'ine gore eslenir (izci, kadin, polis, asker,
# parazit, dev); varlikta olmayan tur 0.
# python tablo_uret.py <proje kok> > tablo_23_11.py
import sys, os, re, struct
G = sys.argv[1]
GUID = {"af60390065d825e43ac61633df6a7584": 0, "4cdf184553bc93f40b50de8ce73cc2b9": 1, "c54c2f0c6a940814f8e9ca4b029f9d99": 2,
        "d1b2f6bae70195748abc52ac5b290fb7": 3, "3bb0db06469a26641b6c78affb0b0176": 4, "39a5690058a05f9498470e8a7cd5aac8": 5}
TR = str.maketrans("ÇĞİÖŞÜçğıöşü", "CGIOSUcgiosu")
def oku(ad):
    t = open(os.path.join(G, "Assets", "Data", ad + ".asset"), encoding="utf-8").read()
    def f(k, varsayilan=None):
        m = re.search(r"^\s*%s: (.+)$" % k, t, re.M)
        return m.group(1).strip() if m else varsayilan
    adet = [0] * 6
    for m in re.finditer(r"- prefab: \{fileID: \d+, guid: ([0-9a-f]{32}), type: 3\}\s*\n\s*adet: (\d+)", t):
        g = m.group(1)
        if g not in GUID: raise SystemExit("bilinmeyen zombi prefabi %s (%s)" % (g, ad))
        adet[GUID[g]] += int(m.group(2))
    hexs = f("kutuMermi")
    kutu = list(struct.unpack("<4i", bytes.fromhex(hexs))) if hexs and re.fullmatch(r"[0-9a-f]+", hexs) else [60, 6, 15, 5]
    boss = f("bossPrefab", "{fileID: 0}")
    isim = f("asamaAdi").strip("'\"")
    isim = re.sub(r"\\u([0-9a-fA-F]{4})", lambda m: chr(int(m.group(1), 16)), isim).translate(TR)
    return dict(ad=isim, adet=adet, aralik=float(f("spawnInterval")), grup=int(f("enemiesPerSpawn")), sinir=int(f("azamiCanli")),
                can=float(f("canCarpani")), hiz=float(f("hizCarpani")), hasar=float(f("hasarCarpani")), mermi=float(f("ammoBoxInterval")),
                kutu=round(kutu[0] / 60.0, 3), kit=int(f("healBoxInterval")), iyi=float(f("saglikKitiOrani")), bomba=int(f("granateBoxInterval")),
                boss="fileID: 0" not in boss, bossOran=float(f("bossSpawnOrani", "1")), karartma=f("karartma", "0") == "1",
                bossCan=float(f("bossCanCarpani", "1")), bossHasar=float(f("bossHasarCarpani", "1")))
def yaz(ad, dosyalar):
    print("%s = [" % ad)
    for d in dosyalar:
        w = oku(d)
        print(' W(%-20s %-22s %4.1f, %d, %2d, %.2f, %.2f, %.2f, %4.1f, %.2f, %2d, %.2f, %2d, boss=%s, bossOran=%.2f, karartma=%s, bossCan=%.2f, bossHasar=%.2f),' % (
            '"%s",' % w["ad"], str(w["adet"]) + ",", w["aralik"], w["grup"], w["sinir"], w["can"], w["hiz"], w["hasar"], w["mermi"], w["kutu"], w["kit"], w["iyi"], w["bomba"],
            w["boss"], w["bossOran"], w["karartma"], w["bossCan"], w["bossHasar"]))
    print("]")
print("# uretildi: tablo_uret.py (23.11), kaynak Assets/Data/*.asset")
print("from sim8 import W")
yaz("KARANTINA", ["Stage_%d" % i for i in range(1, 6)])
yaz("SEHIR", ["Sehir_%d" % i for i in range(1, 7)])
