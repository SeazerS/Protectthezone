# Pompalı prefabındaki tepme bloğunu yeni hisle yazar (C# başlangıç değerleri prefabda ezildiği için dosya yamalanıyor)
import re, sys, os

kok = sys.argv[1]
p = os.path.join(kok, r"Assets\Prefab\Weapons\Pompalı.prefab")
veri = open(p, 'rb').read()
yeni = {
    "dikey": "4.6", "dikeyRastgele": "0.6", "yatay": "0.4", "darbe": "1.7", "darbeYatma": "1.9",
    "kameraVurusSuresi": "0.022", "kameraToparlanmaSuresi": "0.09", "fovVurus": "3.6", "konumVurus": "0.065", "sarsinti": "0.22",
    "geri": "0.12", "yukari": "0.02", "aci": "11", "yanAci": "0.8", "yatma": "2.3", "vurusSuresi": "0.03", "oturmaSuresi": "0.5",
    "sekme": "0.2", "namluBoyu": "1.8", "izBoyu": "0.34",
}
bas = veri.index(b"  tepme:\n") if b"  tepme:\n" in veri else veri.index(b"  tepme:\r\n")
son = veri.index(b"\n  ekranSarsintisi", bas)
blok = veri[bas:son]
sayac = 0
for ad, deger in yeni.items():
    desen = re.compile(rb"(\n    " + ad.encode() + rb": )([-0-9.e]+)")
    blok, n = desen.subn(lambda m: m.group(1) + deger.encode(), blok, count=1)
    if n != 1: print("BULUNAMADI:", ad)
    sayac += n
open(p, 'wb').write(veri[:bas] + blok + veri[son:])
print("yazildi", sayac, "alan")
