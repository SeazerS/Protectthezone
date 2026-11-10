# adaylari olc: once whisper (harf hatasi), hatasiz olanlara dnsmos + AST sentezleyici olasiligi + perde. ses calmaz.
# kullanim: python -I sec3.py <aday klasoru> <parca_no> <parca_sayisi> [ad ...]   -> <aday>/<ad>/olcum.json (kaldigi yerden devam)
import glob, json, os, sys
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
os.cpu_count = lambda: 9          # paralel islemler cekirdekleri bolussun (whisper 8 is parcacigi)
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.join(B, "balta_ses")); sys.path.insert(0, os.path.join(B, "ses3"))
import asr, dnsmos, ses_sinifla
import satirlar3 as S
from olc import perde

sys.stdout.reconfigure(encoding="utf-8")
kok, parca, parca_say = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
secili = set(sys.argv[4:])
# --gpu-yazi: yazi / hata asr_gpu.py'den gelir, burada sadece hatasizlarin olcusu
gpu = "--gpu-yazi" in secili
secili.discard("--gpu-yazi")
tan = None if gpu else asr.Tanima(os.path.join(B, "modeller", "whisper"))
sin = ses_sinifla.Siniflayici()
for i, s in enumerate(S.SATIRLAR):
    if i % parca_say != parca or (secili and s["ad"] not in secili): continue
    ad = s["ad"]
    d = os.path.join(kok, ad)
    yol_olc = os.path.join(d, "olcum.json")
    olcum = json.load(open(yol_olc, encoding="utf-8")) if os.path.exists(yol_olc) else {}
    for w in sorted(glob.glob(os.path.join(d, f"{ad}__*.wav"))):
        n = os.path.basename(w)[len(ad) + 2:-4]
        r = olcum.get(n)
        if r is not None and (r["hata"] != 0 or "sig" in r): continue
        x, sr, _ = ses_sinifla.wav_oku(w)
        if r is None:
            if tan is None: continue
            yazi, lp = tan.yaz(x, sr)
            h = asr.hata_orani(s["metin"], yazi)
            r = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3), sure=round(len(x) / sr, 2))
        h, yazi, lp = r["hata"], r["yazi"], r["lp"]
        if h == 0:
            r["sig"], r["bak"], r["ovr"] = [round(v, 3) for v in dnsmos.puan(x, sr)]
            p = sin.olasilik([ses_sinifla.ozellik(x, sr)])[0]
            r["sentez"] = round(float(p[sin.etiket.index("Speech synthesizer")]), 4)
            # konusma disi insan sesi (nefes, ic cekme, oksuruk): model bazen cumle arasina koyuyor
            r["nefes"] = round(max(float(p[sin.etiket.index(e)]) for e in ("Breathing", "Gasp", "Sigh", "Cough", "Pant", "Snort", "Sniff")), 4)
            r["ilk"] = sin.ilk(p, 3)
            f0, yay = perde(x, sr)
            r["f0"], r["yayilim"] = round(f0), round(yay, 2)
        olcum[n] = r
        json.dump(olcum, open(yol_olc, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad} #{n} hata {h:.2f} lp {lp:.2f} {('SIG %.2f OVR %.2f sentez %.3f yay %.1f' % (r['sig'], r['ovr'], r['sentez'], r['yayilim'])) if h == 0 else ''} | {yazi}", flush=True)
