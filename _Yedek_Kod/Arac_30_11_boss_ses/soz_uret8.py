# -*- coding: utf-8 -*-
# boss sozu adaylari (30.11): chatterbox multilingual (ekran karti), referans GERCEK insan kaydi (FLEURS derin erkek). ses calmaz, wav yazar.
# python soz_uret8.py <cikti> [--ref id ...] [--metin anahtar ...] [--ek n]
import json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import REF, yaz, tr_kucuk
import numpy as np
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

sys.stdout.reconfigure(encoding="utf-8")
# kisa, tehditkar, infazci agzi; her birinde bir duraksama (cene / nefes payi)
METINLER = {
    "isik": "Işıkları ben söndürdüm... Sıra sende.",
    "kacis": "Kaçacak yer yok... Burası artık mezarın.",
    "koku": "Saklan istersen... Seni kokundan bulurum.",
    "kimse": "Kimse gelmeyecek... Yalnız ben geldim.",
    "jen": "Jeneratörün sustuğunda... sen de susacaksın.",
    # 2. tur (kullanici "lafi begenmedim, cok daha etkili olmali"): bossun unvani KARANTINANIN INFAZCISI ile baglantili, kisa, infaz ilani
    "infaz": "Karantina bitti... İnfaz başlıyor.",
    "kacis2": "Kaçış yok... İnfaz başlıyor.",
    "hepsi": "Hepsini öldürdüm... Sıra sende.",
    "olum": "Burada ölüm bile benden korkar.",
    "nefes": "Son nefesini... ben alacağım.",
}
REFLER = ["9440291734787576132", "3490740693686601995"]
AYARLAR = [(0.45, 0.35), (0.6, 0.3), (0.75, 0.4)]
if "--sert" in sys.argv:                                     # 2. tur: daha saldirgan okuma
    sys.argv.remove("--sert"); AYARLAR = [(0.6, 0.3), (0.8, 0.4), (0.95, 0.45)]
TOHUMLAR = [11, 23]

arg = sys.argv[1:]
refler, metinler, ek = [], [], 0
while "--ref" in arg:
    i = arg.index("--ref"); refler.append(arg[i + 1]); del arg[i:i + 2]
while "--metin" in arg:
    i = arg.index("--metin"); metinler.append(arg[i + 1]); del arg[i:i + 2]
if "--ek" in arg:
    i = arg.index("--ek"); ek = int(arg[i + 1]); del arg[i:i + 2]
cikti = arg[0]
refler = refler or REFLER
metinler = metinler or list(METINLER)
tohumlar = TOHUMLAR + [37 + 7 * k for k in range(ek)]
os.makedirs(cikti, exist_ok=True)
kayit_yol = os.path.join(cikti, "adaylar.json")
kayit = json.load(open(kayit_yol, encoding="utf-8")) if os.path.exists(kayit_yol) else []
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
son = None
for rid in refler:
    ref = os.path.join(REF, rid + ".wav")
    for mad in metinler:
        metin = METINLER[mad]
        for ex, cfg in AYARLAR:
            for tohum in tohumlar:
                ad = f"{mad}_r{rid[:4]}_e{int(ex*100)}_c{int(cfg*100)}_s{tohum}"
                yol = os.path.join(cikti, ad + ".wav")
                if os.path.exists(yol): continue
                if son != (ref, ex):
                    m.prepare_conditionals(ref, exaggeration=ex); son = (ref, ex)
                torch.manual_seed(tohum)
                t = time.time()
                # model icinde lower(): "I" / "İ" bozulmasin diye once Turkce kucultulur
                x = m.generate(tr_kucuk(metin), language_id="tr", exaggeration=ex, cfg_weight=cfg, temperature=0.7).squeeze().cpu().numpy()
                yaz(yol, x, m.sr)
                kayit.append(dict(ad=ad, ref=rid, metin=metin, anahtar=mad, ex=ex, cfg=cfg, tohum=tohum, sure=round(len(x) / m.sr, 2)))
                json.dump(kayit, open(kayit_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
                print(f"{ad} -> {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
print("bitti", len(kayit))
