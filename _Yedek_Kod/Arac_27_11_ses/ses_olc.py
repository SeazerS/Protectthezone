# -*- coding: utf-8 -*-
# 27.11 ses denetimi: Assets altindaki her klibin olcumu (sure, kanal, tepe dBFS, RMS dBFS, etkin RMS (sessiz kisimlar haric), tepe / RMS,
# DC kayma, bastaki / sondaki sessizlik, tonal pay (spektrumda en yuksek tepe / medyan, dB: "cin / nota / bip" olcutu), bas / tiz enerji orani).
# python ses_olc.py <proje> <cikti.csv>
import os, sys, subprocess, csv, wave
import numpy as np
P, CIKTI = sys.argv[1], sys.argv[2]
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
SR = 44100


def oku(yol):
    if yol.lower().endswith(".wav"):
        try:
            w = wave.open(yol, "rb")
            n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
            ham = w.readframes(n); w.close()
            if sw == 2:
                x = np.frombuffer(ham, "<i2").astype(np.float32) / 32768.0
                return x.reshape(-1, ch).mean(axis=1), sr, ch
        except Exception:
            pass
    r = subprocess.run([FF, "-v", "error", "-i", yol, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    return np.frombuffer(r.stdout, "<f4").astype(np.float32), SR, -1


def db(v):
    return 20 * np.log10(max(v, 1e-9))


satirlar = []
for kok, _, dosyalar in os.walk(os.path.join(P, "Assets")):
    for f in dosyalar:
        if os.path.splitext(f)[1].lower() not in (".wav", ".mp3", ".ogg", ".aif", ".aiff"):
            continue
        yol = os.path.join(kok, f)
        x, sr, ch = oku(yol)
        if len(x) < 32:
            continue
        tepe = float(np.abs(x).max())
        rms = float(np.sqrt(np.mean(x ** 2)))
        # etkin RMS: 50 ms pencerelerden tepe penceresinin -40 dB'si ustu
        w = max(1, int(0.05 * sr))
        k = len(x) // w
        pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1)) if k > 0 else np.array([rms])
        esik = pr.max() * 0.01
        etkin = float(np.sqrt(np.mean(pr[pr > esik] ** 2))) if (pr > esik).any() else rms
        aktif = np.where(pr > esik)[0]
        bas_ses = aktif[0] * w / sr if len(aktif) else 0.0
        son_ses = (k - 1 - aktif[-1]) * w / sr if len(aktif) else 0.0
        # tonal pay: 0.2 sn'lik en gurultulu bolumun spektrumunda tepe / medyan
        n = min(len(x), int(0.4 * sr))
        bas = int(np.argmax(pr) * w) if k > 0 else 0
        parca = x[max(0, bas - n // 2): max(0, bas - n // 2) + n]
        if len(parca) < 256:
            parca = x[:n]
        S = np.abs(np.fft.rfft(parca * np.hanning(len(parca))))
        fr = np.fft.rfftfreq(len(parca), 1 / sr)
        bant = (fr > 150) & (fr < 8000)
        pay = db(S[bant].max() / max(np.median(S[bant]), 1e-9)) if bant.any() else 0.0
        tepe_hz = float(fr[bant][np.argmax(S[bant])]) if bant.any() else 0.0
        E = S ** 2
        bas_e = E[fr < 200].sum(); tiz_e = E[fr > 4000].sum(); top = E.sum() + 1e-12
        satirlar.append(dict(dosya=os.path.relpath(yol, P), sure=round(len(x) / sr, 2), kanal=ch, tepe_db=round(db(tepe), 1), rms_db=round(db(rms), 1),
                             etkin_db=round(db(etkin), 1), crest=round(db(tepe) - db(etkin), 1), dc=round(float(x.mean()), 4),
                             bas_sessiz=round(bas_ses, 2), son_sessiz=round(son_ses, 2), pay_db=round(pay, 1), tepe_hz=round(tepe_hz),
                             bas_oran=round(bas_e / top, 2), tiz_oran=round(tiz_e / top, 2)))
satirlar.sort(key=lambda r: r["dosya"])
with open(CIKTI, "w", newline="", encoding="utf-8") as fh:
    wr = csv.DictWriter(fh, fieldnames=list(satirlar[0].keys()))
    wr.writeheader(); wr.writerows(satirlar)
print(len(satirlar), "klip ->", CIKTI)
