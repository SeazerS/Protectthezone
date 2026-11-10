# seslendirme 3. tur: chatterbox multilingual (ekran karti, rocm), her satir icin birden cok aday. ses calmaz, wav yazar.
# kullanim: python uret3.py <cikti> <parca_no> <parca_sayisi> [ad ...]
#   cikti/<ad>/<ad>__<n>.wav (24 kHz ham) + cikti/<ad>/adaylar.json (ayarlar)
import json, os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import numpy as np
import torch
import wave
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import satirlar3 as S
from chatterbox.mtl_tts import ChatterboxMultilingualTTS


def tr_kucuk(s):
    # model python lower() kullaniyor: I -> i ve İ -> i + nokta isareti olurdu
    return s.replace("İ", "i").replace("I", "ı").lower()


def yaz(yol, x, sr):
    x = np.asarray(x, dtype=np.float64).reshape(-1)
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


cikti, parca, parca_say = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
secili = set(sys.argv[4:])
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
kosul = {}
satirlar = [s for s in S.SATIRLAR if not secili or s["ad"] in secili]
for i, s in enumerate(satirlar):
    if i % parca_say != parca: continue
    ad = s["ad"]
    d = os.path.join(cikti, ad); os.makedirs(d, exist_ok=True)
    kayit_yol = os.path.join(d, "adaylar.json")
    kayit = json.load(open(kayit_yol, encoding="utf-8")) if os.path.exists(kayit_yol) else []
    ref = S.REFERANS[s["karakter"]]
    if kosul.get("ref") != ref:
        m.prepare_conditionals(ref, exaggeration=s["ayarlar"][0]["ex"])
        kosul["ref"] = ref
    for n, a in enumerate(s["ayarlar"]):
        yol = os.path.join(d, f"{ad}__{n}.wav")
        if os.path.exists(yol): continue
        torch.manual_seed(a["tohum"])
        t = time.time()
        wav = m.generate(tr_kucuk(a.get("metin", s["soylenen"])), language_id="tr", exaggeration=a["ex"], cfg_weight=a["cfg"],
                         temperature=a.get("sicaklik", 0.8))
        x = wav.squeeze().cpu().numpy()
        yaz(yol, x, m.sr)
        kayit.append(dict(n=n, **a, sure=round(len(x) / m.sr, 2), sn=round(time.time() - t, 1)))
        json.dump(kayit, open(kayit_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad} #{n} ex {a['ex']} cfg {a['cfg']} -> {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
