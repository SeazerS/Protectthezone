# aday olcumu (ekran karti ortami): whisper large-v3-turbo yazi / harf hatasi / guven + drama olculeri -> <aday>/<ad>/olcum.json. ses calmaz.
# kullanim: python olcum4.py <aday klasoru> [ad ...]        (olanlar atlanir; "metin" alanina gore hata)
import glob, json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu, drama
import satirlar5 as S

sys.stdout.reconfigure(encoding="utf-8")
kok = sys.argv[1]
secili = set(sys.argv[2:])
tan = asr_gpu.Tanima()
for s in S.SATIRLAR:
    ad = s["ad"]
    if secili and ad not in secili: continue
    d = os.path.join(kok, ad)
    if not os.path.isdir(d): continue
    yol_olc = os.path.join(d, "olcum.json")
    olcum = json.load(open(yol_olc, encoding="utf-8")) if os.path.exists(yol_olc) else {}
    # sadece adaylar.json'a yazilmis (tamamlanmis) wav'lar: uretim surerken yarim dosya okunmasin
    kayit_yol = os.path.join(d, "adaylar.json")
    if not os.path.exists(kayit_yol): continue
    try: kayit = json.load(open(kayit_yol, encoding="utf-8"))
    except json.JSONDecodeError: continue
    isler = []
    for a in kayit:
        n = str(a["n"]); w = os.path.join(d, f"{ad}__{n}.wav")
        if n not in olcum and os.path.exists(w): isler.append((n, w))
    harf = drama.harf_sayisi(s["metin"])
    for i in range(0, len(isler), 8):
        parti = isler[i:i + 8]
        dal = [asr_gpu.oku(w) for _, w in parti]
        for (n, w), (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
            h = asr_gpu.hata_orani(s["metin"], yazi)
            dr = drama.olc(x.astype(np.float64), sr, harf)
            olcum[n] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3), sure=round(len(x) / sr, 2), drama=dr)
            print(f"{ad} #{n} hata {h:.2f} lp {lp:.2f} aralik {dr['f0_aralik_st']:4.1f} yon/sn {dr['yon_degisim_sn']:.2f} hiz {dr['hiz']} | {yazi}", flush=True)
        json.dump(olcum, open(yol_olc, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
