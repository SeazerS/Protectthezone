# -*- coding: utf-8 -*-
# Ingilizce boss sozu adaylarini olc: whisper (turbo / medium, language=en) yazisi + harf hatasi + log olasilik + iki parcanin zamani
# (en uzun duraksama: "...over" | "The execution..."). venv python en_olc.py <klasor> [--model turbo|medium] [wav ...]
import glob, json, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Arac_30_11_boss_ses"))
import numpy as np
from ortak import oku, perde_medyani
sys.stdout.reconfigure(encoding="utf-8")
METIN = "Quarantine is over... The execution begins."


def sade(s):
    return " ".join("".join(c for c in s.lower() if c.isalnum() or c == " ").split())


def hata_orani(ref, hyp):
    a, b = sade(ref), sade(hyp)
    d = list(range(len(b) + 1))
    for i in range(1, len(a) + 1):
        o = d[:]; d[0] = i
        for j in range(1, len(b) + 1):
            d[j] = min(o[j] + 1, d[j - 1] + 1, o[j - 1] + (a[i - 1] != b[j - 1]))
    return d[len(b)] / max(1, len(a))


def parcalar(x, sr):
    """konusma basi / sonu ve en uzun ic duraksama (20 ms pencere, tepeden 26 dB asagisi bos)"""
    w = int(0.02 * sr); k = len(x) // w
    e = 20 * np.log10(np.sqrt((x[:k * w].reshape(k, w) ** 2).mean(axis=1)) + 1e-9)
    dolu = np.where(e > e.max() - 26)[0]
    if len(dolu) < 2: return 0, 0, 0, 0
    bas, son = dolu[0], dolu[-1] + 1
    ic = dolu[(dolu >= bas) & (dolu < son)]
    bos = np.diff(ic); j = int(np.argmax(bos))
    return bas * 0.02, son * 0.02, (ic[j] + 1) * 0.02, ic[j + 1] * 0.02      # bas, son, duraksama basi, ikinci parca basi


class Tanima:
    def __init__(self, model="turbo"):
        import torch, librosa
        from transformers import WhisperForConditionalGeneration, WhisperProcessor
        ad = "openai/whisper-large-v3-turbo" if model == "turbo" else "openai/whisper-medium"
        self.torch, self.librosa = torch, librosa
        self.p = WhisperProcessor.from_pretrained(ad)
        self.m = WhisperForConditionalGeneration.from_pretrained(ad, torch_dtype=torch.float16).to("cuda").eval()

    def yaz(self, dalgalar):
        torch, librosa = self.torch, self.librosa
        x16 = [librosa.resample(x, orig_sr=sr, target_sr=16000) if sr != 16000 else x for x, sr in dalgalar]
        f = self.p(x16, sampling_rate=16000, return_tensors="pt").input_features.to("cuda", torch.float16)
        with torch.inference_mode():
            o = self.m.generate(f, language="en", task="transcribe", num_beams=1, do_sample=False, max_new_tokens=120,
                                return_dict_in_generate=True, output_scores=True)
            lp = self.m.compute_transition_scores(o.sequences, o.scores, normalize_logits=True).float().cpu().numpy()
        metin = self.p.batch_decode(o.sequences, skip_special_tokens=True)
        out = []
        for k, t in enumerate(metin):
            v = lp[k][np.isfinite(lp[k]) & (lp[k] < 0)]
            out.append((t.strip(), float(np.mean(v)) if len(v) else -9.0))
        return out


if __name__ == "__main__":
    arg = sys.argv[1:]
    model = "turbo"
    if "--model" in arg:
        i = arg.index("--model"); model = arg[i + 1]; del arg[i:i + 2]
    klasor = arg[0]
    yollar = arg[1:] or sorted(glob.glob(os.path.join(klasor, "*.wav")))
    tan = Tanima(model)
    sonuc = []
    for i in range(0, len(yollar), 8):
        parti = yollar[i:i + 8]
        dal = [oku(y) for y in parti]
        for y, (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
            b, s, d0, d1 = parcalar(x, sr)
            sonuc.append(dict(ad=os.path.basename(y)[:-4], model=model, yazi=yazi, hata=round(hata_orani(METIN, yazi), 3), lp=round(lp, 3),
                              sure=round(len(x) / sr, 2), bas=round(b, 2), son=round(s, 2), parca1=round(d0 - b, 2), ara=round(d1 - d0, 2),
                              parca2=round(s - d1, 2), perde=round(perde_medyani(x, sr), 1)))
    sonuc.sort(key=lambda s: (s["hata"], -s["lp"]))
    for s in sonuc:
        print("%-34s hata %.2f lp %6.3f | konusma %.2f (1: %.2f ara %.2f 2: %.2f) perde %5.1f | %s"
              % (s["ad"], s["hata"], s["lp"], s["son"] - s["bas"], s["parca1"], s["ara"], s["parca2"], s["perde"], s["yazi"]), flush=True)
    cy = os.path.join(klasor, "olcum_%s.json" % model)
    eski = json.load(open(cy, encoding="utf-8")) if os.path.exists(cy) else []
    eski = [e for e in eski if e["ad"] not in {s["ad"] for s in sonuc}] + sonuc
    json.dump(eski, open(cy, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("yazildi", cy, len(eski))
