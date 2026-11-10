# yerel sinirsel TTS (onnxruntime): Piper tr_TR-dfki (espeak IPA, tr_fonem.py) ve Meta MMS-TTS tur (harf).
# ses calmaz, sadece dizi dondurur.
import json, os, re
import numpy as np
import onnxruntime as ort
import tr_fonem

KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "modeller")


def _oturum(yol):
    so = ort.SessionOptions(); so.intra_op_num_threads = max(1, (os.cpu_count() or 4) - 1)
    return ort.InferenceSession(yol, so, providers=["CPUExecutionProvider"])


def cumleler(metin):
    # cumle sonu noktalamasiyla bol (noktalama cumlede kalir)
    return [c.strip() for c in re.findall(r"[^.!?]+[.!?]*", metin) if c.strip()]


class Piper:
    SR = 22050

    def __init__(self):
        d = os.path.join(KOK, "piper")
        self.s = _oturum(os.path.join(d, "tr_TR-dfki-medium.onnx"))
        self.cfg = json.load(open(os.path.join(d, "tr_TR-dfki-medium.onnx.json"), encoding="utf-8"))
        self.idm = self.cfg["phoneme_id_map"]

    def idler(self, fon):
        ids = [self.idm["^"][0], self.idm["_"][0]]
        for ch in fon:
            if ch not in self.idm: continue
            ids += [self.idm[ch][0], self.idm["_"][0]]
        ids.append(self.idm["$"][0])
        return ids

    def cumle(self, metin, hiz=1.0, gurultu=0.667, sure_gurultu=0.8, seed=None):
        fon = tr_fonem.cumle_ipa(metin)
        ids = self.idler(fon)
        if seed is not None: np.random.seed(seed)
        out = self.s.run(None, {"input": np.array([ids], dtype=np.int64), "input_lengths": np.array([len(ids)], dtype=np.int64),
                                "scales": np.array([gurultu, hiz, sure_gurultu], dtype=np.float32)})[0]
        return out.reshape(-1).astype(np.float64), fon


class MMS:
    SR = 16000

    def __init__(self):
        d = os.path.join(KOK, "mms")
        self.s = _oturum(os.path.join(d, "model.onnx"))
        self.voc = json.load(open(os.path.join(d, "vocab.json"), encoding="utf-8"))

    def cumle(self, metin, **_):
        t = tr_fonem.kucuk(metin)
        t = "".join(c for c in t if c in self.voc).strip()
        t = re.sub(r" +", " ", t)
        ids = [0]
        for c in t: ids += [self.voc[c], 0]
        out = self.s.run(["waveform"], {"input_ids": np.array([ids], dtype=np.int64), "attention_mask": np.ones((1, len(ids)), dtype=np.int64)})[0]
        return out.reshape(-1).astype(np.float64), t


def yaz_wav(yol, x, sr):
    import wave
    x = np.asarray(x, dtype=np.float64)
    tepe = np.max(np.abs(x)) + 1e-9
    if tepe > 0.99: x = x * (0.99 / tepe)
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
