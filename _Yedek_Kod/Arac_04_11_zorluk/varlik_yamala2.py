# 04.11 aksam: boss / dev prefab degerleri (Uygula kopyada calisti; gercekte sadece bu satirlar)
import os, sys

kok = sys.argv[1]
YAMALAR = {
    r"Assets\Prefab\Zombies\enes_baba.prefab": [(b"  heal: 4200\n", b"  heal: 6000\n", 1), (b"  bombaHasari: 600\n", b"  bombaHasari: 450\n", 1)],
    r"Assets\Prefab\Zombies\Pumpkinhulk L Shaw.prefab": [(b"  bombaHasari: 750\n", b"  bombaHasari: 700\n", 1)],
}
for yol, liste in YAMALAR.items():
    p = os.path.join(kok, yol)
    veri = open(p, 'rb').read()
    crlf = b"\r\n" in veri[:5000]
    for eski, yeni, adet in liste:
        if crlf:
            eski = eski.replace(b"\n", b"\r\n"); yeni = yeni.replace(b"\n", b"\r\n")
        n = veri.count(eski)
        if n != adet:
            print(f"ATLANDI {yol}: '{eski.strip()}' {n} kez (beklenen {adet})"); continue
        veri = veri.replace(eski, yeni)
        print(f"yamandi {yol}: {eski.strip()} -> {yeni.strip()}")
    open(p, 'wb').write(veri)
