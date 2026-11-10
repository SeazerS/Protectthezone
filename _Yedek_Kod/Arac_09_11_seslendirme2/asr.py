# Whisper large-v3-turbo (onnx, int8) ile Turkce yaziya dokme: seslendirme telaffuz denetimi. Ses calmaz.
# modul olarak: Tanima(klasor).yaz(dalga, sr) -> (metin, ort_logprob)
import json, os, sys, wave
import numpy as np
import onnxruntime as ort

SR = 16000


def oku_wav(yol):
    w = wave.open(yol); n = w.getnframes(); sr = w.getframerate(); ch = w.getnchannels(); sw = w.getsampwidth()
    d = np.frombuffer(w.readframes(n), dtype="<i2" if sw == 2 else "<i4").astype(np.float64)
    if ch > 1: d = d.reshape(-1, ch).mean(axis=1)
    return d / (32768.0 if sw == 2 else 2147483648.0), sr


def ornekle(x, sr, hedef=SR):
    if sr == hedef: return x
    # bant sinirli yeniden ornekleme (fft): alias yok
    n = int(round(len(x) * hedef / sr))
    X = np.fft.rfft(x)
    m = n // 2 + 1
    Y = np.zeros(m, dtype=complex)
    k = min(m, len(X))
    Y[:k] = X[:k]
    return np.fft.irfft(Y, n) * (n / len(x))


def _hz_mel(f):
    f = np.asarray(f, dtype=np.float64)
    mel = 3.0 * f / 200.0
    ust = f >= 1000.0
    mel = np.where(ust, 15.0 + np.log(np.maximum(f, 1e-10) / 1000.0) / (np.log(6.4) / 27.0), mel)
    return mel


def _mel_hz(m):
    m = np.asarray(m, dtype=np.float64)
    f = 200.0 * m / 3.0
    ust = m >= 15.0
    return np.where(ust, 1000.0 * np.exp((np.log(6.4) / 27.0) * (m - 15.0)), f)


def mel_suzgec(n_mel=128, n_fft=400, sr=SR):
    # librosa.filters.mel(htk=False, norm="slaney") ile ayni
    fft_f = np.linspace(0, sr / 2, n_fft // 2 + 1)
    mel_f = _mel_hz(np.linspace(_hz_mel(0.0), _hz_mel(sr / 2), n_mel + 2))
    fark = np.diff(mel_f)
    rampa = mel_f[:, None] - fft_f[None, :]
    W = np.zeros((n_mel, len(fft_f)))
    for i in range(n_mel):
        alt = -rampa[i] / fark[i]
        ust = rampa[i + 2] / fark[i + 1]
        W[i] = np.maximum(0, np.minimum(alt, ust))
    W *= (2.0 / (mel_f[2:n_mel + 2] - mel_f[:n_mel]))[:, None]
    return W


class Tanima:
    def __init__(self, klasor):
        so = ort.SessionOptions(); so.intra_op_num_threads = max(1, (os.cpu_count() or 4) - 1)
        self.enc = ort.InferenceSession(os.path.join(klasor, "encoder_model_int8.onnx"), so, providers=["CPUExecutionProvider"])
        self.dec = ort.InferenceSession(os.path.join(klasor, "decoder_model_int8.onnx"), so, providers=["CPUExecutionProvider"])
        tok = json.load(open(os.path.join(klasor, "tokenizer.json"), encoding="utf-8"))
        self.id_tok = {v: k for k, v in tok["model"]["vocab"].items()}
        for a in tok["added_tokens"]: self.id_tok[a["id"]] = a["content"]
        self.ozel = {a["id"] for a in tok["added_tokens"]}
        bs = list(range(ord("!"), ord("~") + 1)) + list(range(ord("¡"), ord("¬") + 1)) + list(range(ord("®"), ord("ÿ") + 1))
        cs = bs[:]; n = 0
        for b in range(256):
            if b not in bs: bs.append(b); cs.append(256 + n); n += 1
        self.bayt = {chr(c): b for b, c in zip(bs, cs)}
        self.W = mel_suzgec()
        self.pencere = 0.5 - 0.5 * np.cos(2 * np.pi * np.arange(400) / 400)   # periyodik hann

    def ozellik(self, x):
        x = np.asarray(x, dtype=np.float64)[:480000]
        x = np.pad(x, (0, 480000 - len(x)))
        x = np.pad(x, (200, 200), mode="reflect")
        kare = 1 + (len(x) - 400) // 160
        idx = np.arange(400)[None, :] + 160 * np.arange(kare)[:, None]
        S = np.abs(np.fft.rfft(x[idx] * self.pencere, axis=1)) ** 2
        S = S[:-1].T                                  # (201, 3000)
        m = self.W @ S
        lm = np.log10(np.maximum(m, 1e-10))
        lm = np.maximum(lm, lm.max() - 8.0)
        return ((lm + 4.0) / 4.0).astype(np.float32)[None]

    def coz(self, ids):
        s = "".join(self.id_tok[i] for i in ids if i not in self.ozel)
        return bytes(self.bayt[c] for c in s).decode("utf-8", errors="replace")

    def yaz(self, x, sr):
        x = ornekle(x, sr)
        h = self.enc.run(None, {"input_features": self.ozellik(x)})[0]
        ids = [50258, 50268, 50360, 50364]           # sot, tr, transcribe, notimestamps
        lp = []
        for adim in range(60):
            logit = self.dec.run(["logits"], {"input_ids": np.array([ids], dtype=np.int64), "encoder_hidden_states": h})[0][0, -1].astype(np.float64)
            if adim == 0: logit[[220, 50257]] = -1e9
            logit[50258:] = -1e9                     # ozel / zaman damgasi belirtecleri yok
            l = logit - logit.max(); l = l - np.log(np.exp(l).sum())
            t = int(np.argmax(l))
            if t == 50257: break
            lp.append(l[t]); ids.append(t)
        return self.coz(ids[4:]).strip(), (float(np.mean(lp)) if lp else -9.0)


SIRA = {"1": "birinci", "2": "ikinci", "3": "üçüncü", "4": "dördüncü", "5": "beşinci"}


def sade(s):
    import re
    # Whisper sira sayilarini rakamla yazabiliyor: "3. dalga" = "üçüncü dalga"
    s = re.sub(r"\b([1-5])\.", lambda m: SIRA[m.group(1)], s)
    s = s.replace("İ", "i").replace("I", "ı").lower()
    return "".join(c for c in s if c.isalnum() or c == " ").split()


def hata_orani(ref, hyp):
    # harf hata orani (bosluklar dahil, noktalama haric)
    a, b = " ".join(sade(ref)), " ".join(sade(hyp))
    d = list(range(len(b) + 1))
    for i in range(1, len(a) + 1):
        o = d[:]; d[0] = i
        for j in range(1, len(b) + 1):
            d[j] = min(o[j] + 1, d[j - 1] + 1, o[j - 1] + (a[i - 1] != b[j - 1]))
    return d[len(b)] / max(1, len(a))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    t = Tanima(sys.argv[1])
    for yol in sys.argv[2:]:
        x, sr = oku_wav(yol)
        m, lp = t.yaz(x, sr)
        print(f"{os.path.basename(yol)}\t{lp:.3f}\t{m}", flush=True)
