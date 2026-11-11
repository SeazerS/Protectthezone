# kucuk deneme: referans varyantlari x kisa satirlar x ayarlar -> uret + whisper hata + perde medyani + drama. ses calmaz.
# kullanim: python probe.py <cikti klasoru> <karakter> <ref1.wav> [ref2.wav ...]
import json, os, sys, time, wave
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "hf"))
import numpy as np
import torch
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu, drama
import satirlar5 as S
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

sys.stdout.reconfigure(encoding="utf-8")
cikti, karakter, refler = sys.argv[1], sys.argv[2], sys.argv[3:]
ADLAR = {"spiker": ["seri_cifte", "seri_katliam", "seri_durdurulamaz"], "komuta": ["savunma_kritik", "dalga_3", "temiz_2"]}[karakter]
AYAR = [(1.0, 0.3, 0.8, 0), (1.3, 0.25, 0.8, 1), (1.5, 0.3, 0.8, 2), (1.1, 0.2, 0.7, 3)]
satir = {s["ad"]: s for s in S.SATIRLAR}


def tr_kucuk(s): return s.replace("İ", "i").replace("I", "ı").lower()


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
tan = asr_gpu.Tanima()
os.makedirs(cikti, exist_ok=True)
sonuc = []
for ref in refler:
    ad_ref = os.path.basename(ref)[:-4]
    for ad in ADLAR:
        s = satir[ad]
        for ex, cfg, sic, tohum in AYAR:
            m.prepare_conditionals(ref, exaggeration=ex)
            torch.manual_seed(tohum)
            wav = m.generate(tr_kucuk(s["metin"]), language_id="tr", exaggeration=ex, cfg_weight=cfg, temperature=sic)
            x = wav.squeeze().cpu().numpy()
            yol = os.path.join(cikti, f"{ad_ref}__{ad}__ex{ex}_cfg{cfg}_t{tohum}.wav")
            yaz(yol, x, m.sr)
            (yazi, lp), = tan.yaz([(x.astype(np.float32), m.sr)])
            h = asr_gpu.hata_orani(s["metin"], yazi)
            dr = drama.olc(x.astype(np.float64), m.sr, drama.harf_sayisi(s["metin"]))
            sonuc.append(dict(ref=ad_ref, ad=ad, ex=ex, cfg=cfg, tohum=tohum, hata=round(h, 3), yazi=yazi, sure=round(len(x) / m.sr, 2), f0=dr["f0_med"], aralik=dr["f0_aralik_st"], yon=dr["yon_degisim_sn"], enerji=dr["enerji_aralik_db"], konusma=dr["konusma_sure"]))
            print(f"{ad_ref:16s} {ad:18s} ex{ex} cfg{cfg}: hata {h:.2f} f0 {dr['f0_med']} Hz aralik {dr['f0_aralik_st']:4.1f} yon/sn {dr['yon_degisim_sn']:.2f} konusma {dr['konusma_sure']:.2f}s | {yazi}", flush=True)
            json.dump(sonuc, open(os.path.join(cikti, "probe.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
