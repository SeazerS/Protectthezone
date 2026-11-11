# whisper large-v3-turbo ekran kartinda (rocm, fp16), turkce, aciklamasiz greedy: adaylari hizli yaziya dokme. ses calmaz.
# kullanim: python asr_gpu.py <aday klasoru> [ad ...]   -> <aday>/<ad>/olcum.json'a yazi / hata / lp (olan atlanir)
import glob, json, os, re, sys, struct
os.environ.setdefault("HF_HOME", r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\hf")
import numpy as np
import torch
import librosa
from transformers import WhisperForConditionalGeneration, WhisperProcessor
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import satirlar6 as S

sys.stdout.reconfigure(encoding="utf-8")
SIRA = {"1": "birinci", "2": "ikinci", "3": "üçüncü", "4": "dördüncü", "5": "beşinci"}


SAYI = {"1": "bir", "2": "iki", "3": "üç", "4": "dört", "5": "beş"}


def sade(s):
    # arac\asr.py ile ayni: whisper sira sayilarini rakamla yazabiliyor
    s = re.sub(r"\b([1-5])\.", lambda m: SIRA[m.group(1)], s)
    # 6. tur: "3'lü öldürme" = "üçlü öldürme" (rakam + ek)
    s = re.sub(r"\b([1-5])'(\w+)", lambda m: SAYI[m.group(1)] + m.group(2), s)
    s = s.replace("İ", "i").replace("I", "ı").lower()
    return "".join(c for c in s if c.isalnum() or c == " ").split()


def hata_orani(ref, hyp):
    a, b = " ".join(sade(ref)), " ".join(sade(hyp))
    d = list(range(len(b) + 1))
    for i in range(1, len(a) + 1):
        o = d[:]; d[0] = i
        for j in range(1, len(b) + 1):
            d[j] = min(o[j] + 1, d[j - 1] + 1, o[j - 1] + (a[i - 1] != b[j - 1]))
    return d[len(b)] / max(1, len(a))


def oku(yol):
    b = open(yol, "rb").read()
    i, fmt, sr, ch, bit, veri = 12, None, None, None, None, None
    while i + 8 <= len(b):
        ad, boy = b[i:i + 4], struct.unpack("<I", b[i + 4:i + 8])[0]
        if ad == b"fmt ": fmt, ch, sr = struct.unpack("<HHI", b[i + 8:i + 16]); bit = struct.unpack("<H", b[i + 22:i + 24])[0]
        elif ad == b"data": veri = b[i + 8:i + 8 + boy]
        i += 8 + boy + (boy & 1)
    x = np.frombuffer(veri, dtype="<f4").astype(np.float32) if fmt == 3 else np.frombuffer(veri, dtype="<i2").astype(np.float32) / 32768.0
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


class Tanima:
    def __init__(self):
        self.p = WhisperProcessor.from_pretrained("openai/whisper-large-v3-turbo")
        self.m = WhisperForConditionalGeneration.from_pretrained("openai/whisper-large-v3-turbo", torch_dtype=torch.float16).to("cuda").eval()

    def yaz(self, dalgalar):
        # dalgalar: [(x, sr)] -> [(yazi, ortalama log olasilik)]
        x16 = [librosa.resample(x, orig_sr=sr, target_sr=16000) if sr != 16000 else x for x, sr in dalgalar]
        f = self.p(x16, sampling_rate=16000, return_tensors="pt").input_features.to("cuda", torch.float16)
        with torch.inference_mode():
            o = self.m.generate(f, language="tr", task="transcribe", num_beams=1, do_sample=False, max_new_tokens=120,
                                return_dict_in_generate=True, output_scores=True)
            lp = self.m.compute_transition_scores(o.sequences, o.scores, normalize_logits=True).float().cpu().numpy()
        metin = self.p.batch_decode(o.sequences, skip_special_tokens=True)
        out = []
        for k, t in enumerate(metin):
            v = lp[k][np.isfinite(lp[k]) & (lp[k] < 0)]
            out.append((t.strip(), float(np.mean(v)) if len(v) else -9.0))
        return out


if __name__ == "__main__":
    kok = sys.argv[1]
    secili = set(sys.argv[2:])
    tan = Tanima()
    for s in S.SATIRLAR:
        ad = s["ad"]
        if secili and ad not in secili: continue
        d = os.path.join(kok, ad)
        yol_olc = os.path.join(d, "olcum.json")
        olcum = json.load(open(yol_olc, encoding="utf-8")) if os.path.exists(yol_olc) else {}
        isler = []
        for w in sorted(glob.glob(os.path.join(d, f"{ad}__*.wav"))):
            n = os.path.basename(w)[len(ad) + 2:-4]
            if n not in olcum: isler.append((n, w))
        for i in range(0, len(isler), 8):
            parti = isler[i:i + 8]
            dal = [oku(w) for _, w in parti]
            for (n, w), (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
                h = hata_orani(s["metin"], yazi)
                olcum[n] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3), sure=round(len(x) / sr, 2))
                print(f"{ad} #{n} hata {h:.2f} lp {lp:.2f} | {yazi}", flush=True)
        json.dump(olcum, open(yol_olc, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
