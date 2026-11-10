# seslendirme adaylarini olcer: whisper yazisi, perde, dnsmos, AudioSet (AST) "Speech synthesizer" / erkek / bagirma olasiligi.
# robotluk icin AST sentezleyici olasiligi + DNSMOS SIG, telaffuz icin whisper. ses calmaz.
# kullanim: python -I degerlendir.py <cikti.json|-> <wav kaliplari ...>   (ozet satiri icin --ozet <etiket>)
import glob, json, os, sys
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.join(B, "balta_ses")); sys.path.insert(0, os.path.join(B, "ses3"))
import asr, dnsmos, ses_sinifla
from olc import perde

sys.stdout.reconfigure(encoding="utf-8")
ETIKET = ["Speech synthesizer", "Male speech, man speaking", "Female speech, woman speaking", "Shout", "Yell", "Narration, monologue", "Radio"]
_t, _s = None, None


def oku(yol):
    x, sr, _ = ses_sinifla.wav_oku(yol)
    return x, sr


def olc(yollar, yazi=True):
    global _t, _s
    if yazi and _t is None: _t = asr.Tanima(os.path.join(B, "modeller", "whisper"))
    if _s is None: _s = ses_sinifla.Siniflayici()
    out = []
    for y in yollar:
        x, sr = oku(y)
        r = {"dosya": y, "ad": os.path.basename(y), "sure": round(len(x) / sr, 2)}
        if yazi: r["yazi"], r["lp"] = _t.yaz(x, sr)
        r["f0"], r["yayilim"] = perde(x, sr)
        r["sig"], r["bak"], r["ovr"] = dnsmos.puan(x, sr)
        p = _s.olasilik([ses_sinifla.ozellik(x, sr)])[0]
        for e in ETIKET: r[e] = round(float(p[_s.etiket.index(e)]), 4)
        out.append(r)
    return out


if __name__ == "__main__":
    arg = sys.argv[1:]
    ozet = None
    if "--ozet" in arg:
        i = arg.index("--ozet"); ozet = arg[i + 1]; del arg[i:i + 2]
    hedef, kaliplar = arg[0], arg[1:]
    yollar = [d for k in kaliplar for d in sorted(glob.glob(k))]
    R = olc(yollar, yazi=ozet is None)
    if hedef != "-": json.dump(R, open(hedef, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    if ozet:
        a = lambda k: np.mean([r[k] for r in R])
        print(f"{ozet:34s} n={len(R):3d} sentez {a('Speech synthesizer'):.3f}  erkek {a('Male speech, man speaking'):.2f}  SIG {a('sig'):.2f} OVR {a('ovr'):.2f}  perde yayilimi {a('yayilim'):.1f}")
    else:
        for r in R:
            print(f"{r['ad']:30s} {r['sure']:5.2f}s f0 {r['f0']:4.0f} yay {r['yayilim']:4.1f} SIG {r['sig']:.2f} OVR {r['ovr']:.2f} sentez {r['Speech synthesizer']:.3f} erkek {r['Male speech, man speaking']:.2f} kadin {r['Female speech, woman speaking']:.2f} | {r['yazi']}")
