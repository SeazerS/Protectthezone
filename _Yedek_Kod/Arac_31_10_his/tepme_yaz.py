# silah prefablarindaki "tepme:" (GeriTepme) blogunu yeni degerlerle yeniden yazar. Kullanim: python tepme_yaz.py <proje_koku>
import sys, os, re

ALANLAR = ["dikey", "dikeyRastgele", "yatay", "toparlanma", "darbe", "darbeYatma",
           "kameraVurusSuresi", "kameraToparlanmaSuresi", "kameraGecikme", "fovVurus", "konumVurus", "sarsinti",
           "geri", "yukari", "aci", "yanAci", "yatma", "vurusSuresi", "oturmaSuresi", "sekme", "merkez",
           "birikimArtisi", "birikimGeri", "birikimAci", "namluBoyu", "izAraligi", "izBoyu"]

DEGERLER = {
    "Pompalı.prefab": dict(dikey=3.6, dikeyRastgele=0.5, yatay=0.3, toparlanma=0.82, darbe=1.2, darbeYatma=1.3,
                               kameraVurusSuresi=0.025, kameraToparlanmaSuresi=0.075, kameraGecikme=0.07, fovVurus=2.4, konumVurus=0.045, sarsinti=0.12,
                               geri=0.09, yukari=0.014, aci=8.5, yanAci=0.6, yatma=1.6, vurusSuresi=0.032, oturmaSuresi=0.48, sekme=0.15,
                               merkez=(0.248, -0.214, 0.298), birikimArtisi=0, birikimGeri=0.015, birikimAci=1.5,
                               namluBoyu=1.45, izAraligi=3, izBoyu=0.3),
    "Magnum.prefab": dict(dikey=3.0, dikeyRastgele=0.3, yatay=0.12, toparlanma=0.88, darbe=0.9, darbeYatma=0.9,
                          kameraVurusSuresi=0.025, kameraToparlanmaSuresi=0.06, kameraGecikme=0.05, fovVurus=1.3, konumVurus=0.012, sarsinti=0,
                          geri=0.03, yukari=0.007, aci=9.0, yanAci=0.4, yatma=2.2, vurusSuresi=0.03, oturmaSuresi=0.32, sekme=0.3,
                          merkez=(0.246, -0.204, 0.615), birikimArtisi=0.2, birikimGeri=0.008, birikimAci=2.5,
                          namluBoyu=1.1, izAraligi=1, izBoyu=0.46),
    "Sniper.prefab": dict(dikey=2.4, dikeyRastgele=0.3, yatay=0.25, toparlanma=0.9, darbe=0.7, darbeYatma=0.9,
                          kameraVurusSuresi=0.03, kameraToparlanmaSuresi=0.08, kameraGecikme=0.08, fovVurus=1.6, konumVurus=0.03, sarsinti=0,
                          geri=0.04, yukari=0.008, aci=4.0, yanAci=0.3, yatma=1.2, vurusSuresi=0.035, oturmaSuresi=0.42, sekme=0.18,
                          merkez=(0.275, -0.293, 0.215), birikimArtisi=0, birikimGeri=0.015, birikimAci=1.5,
                          namluBoyu=1.25, izAraligi=1, izBoyu=0.55),
}


def sayi(v):
    if isinstance(v, int): return str(v)
    s = repr(float(v))
    return s[:-2] if s.endswith(".0") else s


def blok(d):
    satirlar = ["  tepme:\n"]
    for a in ALANLAR:
        v = d[a]
        if a == "merkez":
            satirlar.append("    merkez: {x: %s, y: %s, z: %s}\n" % tuple(sayi(x) for x in v))
        else:
            satirlar.append("    %s: %s\n" % (a, sayi(v)))
    return satirlar


def yaz(kok):
    klasor = os.path.join(kok, "Assets", "Prefab", "Weapons")
    for ad, d in DEGERLER.items():
        yol = os.path.join(klasor, ad)
        with open(yol, "r", encoding="utf-8", newline="") as f:
            satir = f.readlines()
        bas = [i for i, s in enumerate(satir) if s.rstrip("\r\n") == "  tepme:"]
        if len(bas) != 1:
            print("HATA", ad, "tepme blogu sayisi", len(bas)); continue
        i = bas[0] + 1
        while i < len(satir) and satir[i].startswith("    "): i += 1
        son = "\r\n" if satir[0].endswith("\r\n") else "\n"
        yeni = [s.replace("\n", son) for s in blok(d)]
        satir[bas[0]:i] = yeni
        with open(yol, "w", encoding="utf-8", newline="") as f:
            f.writelines(satir)
        print("yazildi", ad, "satir", bas[0] + 1, "-", bas[0] + len(yeni))


if __name__ == "__main__":
    yaz(sys.argv[1])
