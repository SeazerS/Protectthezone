# zorluk turu: sahne / prefab dosyalarinda sadece gereken satirlar (Unity serilestirmesini bozmadan, bayt duzeyinde)
import os, sys

kok = sys.argv[1]
sadece = sys.argv[2].split(',') if len(sys.argv) > 2 else None

YAMALAR = {
    r"Assets\Scenes\AnaMenu.unity": [
        (b"ki elektrik kutusunu koru.", b"ki trafoyu koru.", 1),
        (b"r, elektrik kutusu) sald", b"r, trafo) sald", 1),
    ],
    r"Assets\Scenes\SampleScene.unity": [(b"  baslangicBomba: 3\n", b"  baslangicBomba: 2\n", 1)],
    r"Assets\Scenes\KarantinaSokagi.unity": [(b"  baslangicBomba: 3\n", b"  baslangicBomba: 2\n", 1)],
    r"Assets\Prefab\Zombies\enes_baba.prefab": [(b"  heal: 3000\n", b"  heal: 4200\n", 1), (b"  bombaHasari: 1000\n", b"  bombaHasari: 600\n", 1)],
    r"Assets\Prefab\Zombies\Pumpkinhulk L Shaw.prefab": [(b"  bombaHasari: 800\n", b"  bombaHasari: 750\n", 1)],
}

for yol, liste in YAMALAR.items():
    if sadece and not any(s in yol for s in sadece):
        continue
    p = os.path.join(kok, yol)
    veri = open(p, 'rb').read()
    crlf = b"\r\n" in veri[:5000]
    for eski, yeni, adet in liste:
        if crlf:
            eski = eski.replace(b"\n", b"\r\n"); yeni = yeni.replace(b"\n", b"\r\n")
        n = veri.count(eski)
        if n != adet:
            print(f"ATLANDI {yol}: '{eski[:40]}' {n} kez (beklenen {adet})")
            continue
        veri = veri.replace(eski, yeni)
        print(f"yamandi {yol}: {eski.strip()[:50]} -> {yeni.strip()[:50]}")
    open(p, 'wb').write(veri)
