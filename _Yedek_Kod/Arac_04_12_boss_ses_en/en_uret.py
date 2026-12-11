# -*- coding: utf-8 -*-
# 04.12: Ingilizce fragman icin boss sozu adaylari. Iki model (Ingilizce chatterbox + cok dilli 'en'), referans Turkce surumdeki derin erkek
# sesleri (FLEURS), boss ayni ses kimligiyle konussun. Ses calmaz, wav yazar.
# venv python en_uret.py <cikti> [--metin anahtar ...] [--model en|mtl ...]
import json, os, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Arac_30_11_boss_ses"))
from ortak import REF, yaz
import torch

sys.stdout.reconfigure(encoding="utf-8")
# ekrandaki alt yazi ile ayni soz
METINLER = {
    "infaz": "Quarantine is over... The execution begins.",
}
REFLER = ["3490740693686601995", "9440291734787576132"]
AYARLAR = [(0.6, 0.3), (0.8, 0.4), (0.95, 0.45)]          # (abarti, cfg): Turkce 2. turdaki sert okuma
TOHUMLAR = [11, 23]

arg = sys.argv[1:]
metinler, modeller = [], []
while "--metin" in arg:
    i = arg.index("--metin"); metinler.append(arg[i + 1]); del arg[i:i + 2]
while "--model" in arg:
    i = arg.index("--model"); modeller.append(arg[i + 1]); del arg[i:i + 2]
cikti = arg[0]
metinler = metinler or list(METINLER)
modeller = modeller or ["en", "mtl"]
os.makedirs(cikti, exist_ok=True)
kayit_yol = os.path.join(cikti, "adaylar.json")
kayit = json.load(open(kayit_yol, encoding="utf-8")) if os.path.exists(kayit_yol) else []
for mk in modeller:
    if mk == "en":
        from chatterbox.tts import ChatterboxTTS
        m = ChatterboxTTS.from_pretrained(device="cuda")
    else:
        from chatterbox.mtl_tts import ChatterboxMultilingualTTS
        m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
    son = None
    for rid in REFLER:
        ref = os.path.join(REF, rid + ".wav")
        for mad in metinler:
            metin = METINLER[mad]
            for ex, cfg in AYARLAR:
                for tohum in TOHUMLAR:
                    ad = f"{mad}_{mk}_r{rid[:4]}_e{int(ex*100)}_c{int(cfg*100)}_s{tohum}"
                    yol = os.path.join(cikti, ad + ".wav")
                    if os.path.exists(yol): continue
                    if son != (ref, ex):
                        m.prepare_conditionals(ref, exaggeration=ex); son = (ref, ex)
                    torch.manual_seed(tohum)
                    t = time.time()
                    if mk == "en":
                        x = m.generate(metin, exaggeration=ex, cfg_weight=cfg, temperature=0.7)
                    else:
                        x = m.generate(metin, language_id="en", exaggeration=ex, cfg_weight=cfg, temperature=0.7)
                    x = x.squeeze().cpu().numpy()
                    yaz(yol, x, m.sr)
                    kayit.append(dict(ad=ad, model=mk, ref=rid, metin=metin, anahtar=mad, ex=ex, cfg=cfg, tohum=tohum, sure=round(len(x) / m.sr, 2)))
                    json.dump(kayit, open(kayit_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
                    print(f"{ad} -> {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
    del m
    torch.cuda.empty_cache()
print("bitti", len(kayit))
