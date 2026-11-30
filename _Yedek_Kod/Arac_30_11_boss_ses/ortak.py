# -*- coding: utf-8 -*-
# 30.11 boss sozu araclarinin ortak parcasi: yollar (E:\ptz_tts, gecici klasordeki venv / modeller silinmisti), wav okuma / yazma,
# Turkce harf hatasi, iki ayri whisper (large-v3-turbo + medium) ile yazi. Ses calmaz.
import os, re, struct, wave
os.environ["HF_HOME"] = r"E:\ptz_tts\hf"
os.environ.setdefault("HF_HUB_OFFLINE", "1")
import numpy as np

PY = r"E:\ptz_tts\venv\Scripts\python.exe"
REF = r"E:\ptz_tts\referans\fleurs_dev\dev"
TSV = r"E:\ptz_tts\referans\data\tr_tr\dev.tsv"
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
PROJE = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone"


def tr_kucuk(s): return s.replace("İ", "i").replace("I", "ı").lower()


def sade(s):
    s = tr_kucuk(s)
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
    if fmt == 3: x = np.frombuffer(veri, dtype="<f4" if bit == 32 else "<f8").astype(np.float32)
    else: x = np.frombuffer(veri, dtype="<i2").astype(np.float32) / 32768.0
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


class Tanima:
    """whisper ekran kartinda; model: 'turbo' (large-v3-turbo) ya da 'medium' (bagimsiz ikinci kapi)"""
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
            o = self.m.generate(f, language="tr", task="transcribe", num_beams=1, do_sample=False, max_new_tokens=120,
                                return_dict_in_generate=True, output_scores=True)
            lp = self.m.compute_transition_scores(o.sequences, o.scores, normalize_logits=True).float().cpu().numpy()
        metin = self.p.batch_decode(o.sequences, skip_special_tokens=True)
        out = []
        for k, t in enumerate(metin):
            v = lp[k][np.isfinite(lp[k]) & (lp[k] < 0)]
            out.append((t.strip(), float(np.mean(v)) if len(v) else -9.0))
        return out


def perde_medyani(x, sr, alt=40, ust=300):
    import parselmouth
    p = parselmouth.Sound(np.asarray(x, dtype=np.float64), sampling_frequency=sr).to_pitch(pitch_floor=alt, pitch_ceiling=ust)
    f = p.selected_array["frequency"]; f = f[f > 0]
    return float(np.median(f)) if len(f) else 0.0
