# SesKutuphanesi.asset'e yeni klipleri ekler (vurusOldurme satirinin altina), varsa dokunmaz
import sys, os
kok = sys.argv[1]
guids = {"seriBasamak": "a4c60eee38e53404abcae57c208c4678", "bombaYok": "cd84a52c40dd53841937f225032bfbab", "pompaliGumleme": "800fbc4b1f3b0ea4e84c9b0ae4c00415"}
p = os.path.join(kok, r"Assets\Resources\SesKutuphanesi.asset")
veri = open(p, 'rb').read()
nl = b"\r\n" if b"\r\n" in veri else b"\n"
eklenecek = b""
for ad, g in guids.items():
    if (b"  " + ad.encode() + b":") in veri:
        print("zaten var:", ad); continue
    eklenecek += b"  " + ad.encode() + b": {fileID: 8300000, guid: " + g.encode() + b", type: 3}" + nl
if eklenecek:
    i = veri.index(b"  vurusOldurme:")
    j = veri.index(nl, i) + len(nl)
    veri = veri[:j] + eklenecek + veri[j:]
    open(p, 'wb').write(veri)
    print("eklendi:", p)
