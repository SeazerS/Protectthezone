# 6. tur aday olcumu: whisper (ekran karti) harf hatasi + drama + VURGU -> <aday>/<ad>/olcum.json. ses calmaz.
# kullanim: python olcum6.py <aday klasoru> [ad ...]
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu, drama, vurgu
import satirlar6 as S

sys.stdout.reconfigure(encoding="utf-8")
kok = sys.argv[1]
secili = set(sys.argv[2:])
tan = asr_gpu.Tanima()
for s in S.SATIRLAR:
    ad = s["ad"]
    if secili and ad not in secili: continue
    d = os.path.join(kok, ad)
    kayit_yol = os.path.join(d, "adaylar.json")
    if not os.path.exists(kayit_yol): continue
    yol_olc = os.path.join(d, "olcum.json")
    olcum = json.load(open(yol_olc, encoding="utf-8")) if os.path.exists(yol_olc) else {}
    try: kayit = json.load(open(kayit_yol, encoding="utf-8"))
    except json.JSONDecodeError: continue
    isler = [(str(a["n"]), os.path.join(d, f"{ad}__{a['n']}.wav")) for a in kayit if str(a["n"]) not in olcum]
    harf = drama.harf_sayisi(s["metin"])
    for i in range(0, len(isler), 8):
        parti = isler[i:i + 8]
        dal = [asr_gpu.oku(w) for _, w in parti]
        for (n, w), (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
            h = asr_gpu.hata_orani(s["metin"], yazi)
            dr = drama.olc(x.astype(np.float64), sr, harf)
            vu = vurgu.olc(x, sr)
            olcum[n] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3), sure=round(len(x) / sr, 2), drama=dr, vurgu=vu, puan=vurgu.puan(vu, dr, s["karakter"]))
            print(f"{ad} #{n} hata {h:.2f} puan {olcum[n]['puan']:5.2f} tepe_std {vu['tepe_std_db']:4.1f} atak {vu['atak_ms']:4.0f} f0 {dr['f0_med']} | {yazi}", flush=True)
        json.dump(olcum, open(yol_olc, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
