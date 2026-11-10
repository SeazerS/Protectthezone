# fleurs tr erkek kayitlari: sure, perde, perde yayilimi, dnsmos. referans ses secimi icin. ses calmaz.
# kullanim: python -I ref_tara.py <tsv> <wav klasoru> <cikti.json>
import csv, json, os, sys
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\arac")
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr, dnsmos
from olc import perde

sys.stdout.reconfigure(encoding="utf-8")


def oku(yol):
    # pcm16 ve 32 bit kayan nokta (fleurs) wav
    import struct
    b = open(yol, "rb").read()
    i, fmt, sr, ch, bit, veri = 12, None, None, None, None, None
    while i + 8 <= len(b):
        ad, boy = b[i:i + 4], struct.unpack("<I", b[i + 4:i + 8])[0]
        if ad == b"fmt ": fmt, ch, sr = struct.unpack("<HHI", b[i + 8:i + 16]); bit = struct.unpack("<H", b[i + 22:i + 24])[0]
        elif ad == b"data": veri = b[i + 8:i + 8 + boy]
        i += 8 + boy + (boy & 1)
    if fmt == 3: x = np.frombuffer(veri, dtype="<f4" if bit == 32 else "<f8").astype(np.float64)
    else: x = np.frombuffer(veri, dtype="<i2").astype(np.float64) / 32768.0
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


asr.oku_wav = oku
tsv, klasor, cikti = sys.argv[1:4]
satirlar = [r for r in csv.reader(open(tsv, encoding="utf-8"), delimiter="\t")]
sonuc = []
for r in satirlar:
    ad, metin, cins = r[1], r[2], r[-1]
    yol = os.path.join(klasor, ad)
    if cins != "MALE" or not os.path.exists(yol): continue
    x, sr = asr.oku_wav(yol)
    sure = len(x) / sr
    if sure < 6.0: continue
    f0, yay = perde(x, sr)
    sig, bak, ovr = dnsmos.puan(x, sr)
    tepe = float(np.max(np.abs(x)))
    sonuc.append(dict(ad=ad, metin=metin, sure=round(sure, 2), f0=round(f0), yayilim=round(yay, 2), sig=round(sig, 2), bak=round(bak, 2), ovr=round(ovr, 2), tepe=round(tepe, 3)))
    print(f"{ad} {sure:5.1f}s f0 {f0:4.0f} yay {yay:4.1f} SIG {sig:.2f} BAK {bak:.2f} OVR {ovr:.2f}", flush=True)
json.dump(sonuc, open(cikti, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("toplam", len(sonuc))
