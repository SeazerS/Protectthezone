# 6. tur referans taramasi: FLEURS tr dev ERKEK kayitlari (gercek insan, CC BY 4.0). ses calmaz.
# her kayit: perde medyani (derin mi), perde araligi / std (canli mi), enerji dinamigi (vurgulu mu), sessizlik / konusma orani (temiz mi),
# konusmaci gomusu (chatterbox ses kodlayici) -> 5. turun referanslarina benzerlik (ayni kisi olmasin) + kendi aralarinda kume.
# kullanim: python ref_tara6.py <cikti.json>
import csv, json, os, sys
os.environ.setdefault("HF_HOME", r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\hf")
import numpy as np
import librosa
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import drama

B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
KLASOR = os.path.join(B, "referans_ses", "fleurs_dev", "dev")
TSV = os.path.join(B, "referans_ses", "dev.tsv")
# onceki turlarin referanslari (ayni ses kimligi bu tur kullanilmasin)
ESKI = ["9440291734787576132", "3490740693686601995"]
sys.stdout.reconfigure(encoding="utf-8")

satir = {}
with open(TSV, encoding="utf-8") as f:
    for r in csv.reader(f, delimiter="\t", quoting=csv.QUOTE_NONE):
        if len(r) >= 7: satir[r[1]] = dict(metin=r[2], cins=r[-1])
erkek = [k for k, v in satir.items() if v["cins"] == "MALE" and os.path.exists(os.path.join(KLASOR, k))]
print("erkek kayit:", len(erkek), flush=True)

import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
ve = m.ve

sonuc = {}
for i, k in enumerate(sorted(erkek)):
    y, sr = librosa.load(os.path.join(KLASOR, k), sr=16000)
    if len(y) < 16000 * 3: continue
    d = drama.olc(y.astype(np.float64), 16000, drama.harf_sayisi(satir[k]["metin"]))
    rms = librosa.feature.rms(y=y, frame_length=800, hop_length=160)[0]
    db = 20 * np.log10(rms + 1e-9)
    # temizlik: en sessiz %10 ile konusmanin %90'i arasi fark (yuksek = az gurultu)
    temiz = float(np.percentile(db, 90) - np.percentile(db, 8))
    # vurgu: hece tepeleri (~ 4 Hz zarfin tepeleri) arasindaki dB farki - duz okumada tepeler esit
    zarf = librosa.util.normalize(np.convolve(rms, np.ones(8) / 8, mode="same"))
    tepe_i = librosa.util.peak_pick(zarf, pre_max=6, post_max=6, pre_avg=6, post_avg=6, delta=0.05, wait=8)
    tepe_db = db[tepe_i] if len(tepe_i) > 3 else np.array([0.0])
    vurgu = float(np.std(tepe_db))
    gomu = ve.embeds_from_wavs([y], sample_rate=16000)
    sonuc[k[:-4]] = dict(sure=round(len(y) / 16000, 1), f0=d["f0_med"], aralik=d["f0_aralik_st"], std=d["f0_std_st"], yon=d["yon_degisim_sn"],
                         enerji=d["enerji_aralik_db"], hiz=d["hiz"], temiz=round(temiz, 1), vurgu=round(vurgu, 2),
                         metin=satir[k]["metin"], gomu=np.asarray(gomu).reshape(-1).tolist())
    if i % 20 == 0: print(i, k, sonuc[k[:-4]]["f0"], flush=True)

# benzerlik: eski referanslara en yuksek kosinus
adlar = list(sonuc)
G = np.array([sonuc[a]["gomu"] for a in adlar]); G /= np.linalg.norm(G, axis=1, keepdims=True)
eski = [adlar.index(e) for e in ESKI if e in adlar]
for j, a in enumerate(adlar):
    sonuc[a]["eskiye_benzer"] = round(float(max(G[j] @ G[e] for e in eski)), 3) if eski else 0.0
# kumeleme: kosinus > 0.80 ayni kisi say (basit acgozlu)
kume = {}
sira = sorted(range(len(adlar)), key=lambda j: adlar[j])
etiket = 0
for j in sira:
    if adlar[j] in kume: continue
    for q in sira:
        if adlar[q] not in kume and G[j] @ G[q] > 0.80: kume[adlar[q]] = etiket
    etiket += 1
for a in adlar:
    sonuc[a]["kume"] = kume[a]
    del sonuc[a]["gomu"]
json.dump(sonuc, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("kume sayisi:", etiket, " eski kumeleri:", sorted({kume[e] for e in ESKI if e in kume}))
