# -*- coding: utf-8 -*-
# 07.12 yayin paketi (Fable D6): yayin build klasorunu "Protect The Zone/" ust klasoruyle zip'ler, *_BurstDebugInformation_DoNotShip HARIC.
# Sonra zip'i bos bir klasore acar ve her dosyanin sha1'ini kaynakla karsilastirir; zip boyutunu itch'in 1 GB varsayilan sinirina gore yazar.
# python paketle07.py <yayin oyun klasoru> <zip yolu> <acma klasoru (silinip yeniden kurulur)>
import hashlib, os, shutil, sys, zipfile

kaynak, zip_yolu, acma = sys.argv[1], sys.argv[2], sys.argv[3]
UST = "Protect The Zone"

def ozet(p):
    h = hashlib.sha1()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()

dosyalar = []
for kok, klasorler, adlar in os.walk(kaynak):
    klasorler[:] = [k for k in klasorler if not k.endswith("_DoNotShip")]
    for a in adlar:
        p = os.path.join(kok, a)
        dosyalar.append((p, os.path.relpath(p, kaynak).replace("\\", "/")))
dosyalar.sort(key=lambda x: x[1])
assert not any("DoNotShip" in r for _, r in dosyalar)
ham = sum(os.path.getsize(p) for p, _ in dosyalar)
if os.path.exists(zip_yolu):
    os.remove(zip_yolu)
with zipfile.ZipFile(zip_yolu, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for p, r in dosyalar:
        z.write(p, UST + "/" + r)
zb = os.path.getsize(zip_yolu)
print(f"zip: {zip_yolu}")
print(f"dosya {len(dosyalar)}, acik boyut {ham / 1048576:.1f} MB, zip {zb / 1048576:.1f} MB ({zb / 1e9:.3f} GB ondalik)")
print(("TAMAM" if zb < 1_000_000_000 else "HATA ") + " zip itch 1 GB sinirinin altinda")

if os.path.exists(acma):
    shutil.rmtree(acma)
os.makedirs(acma)
with zipfile.ZipFile(zip_yolu) as z:
    bozuk = z.testzip()
    z.extractall(acma)
print(("TAMAM" if bozuk is None else "HATA ") + f" zip CRC denetimi ({bozuk})")
farkli = eksik = 0
for p, r in dosyalar:
    q = os.path.join(acma, UST, r)
    if not os.path.exists(q):
        eksik += 1
    elif ozet(p) != ozet(q):
        farkli += 1
fazla = sum(len(a) for _, _, a in os.walk(acma)) - len(dosyalar)
print(("TAMAM" if farkli == 0 and eksik == 0 and fazla == 0 else "HATA ") + f" acilan zip = yayin klasoru (sha1): farkli {farkli}, eksik {eksik}, fazla {fazla}")
exe = os.path.join(acma, UST, "Protect The Zone.exe")
print(("TAMAM" if os.path.exists(exe) else "HATA ") + " acilan pakette Protect The Zone.exe var")
