# -*- coding: utf-8 -*-
# saf ton (cin / nota / bip) olcutu: spektrumdaki en guclu tepe, cevresindeki 1/3 oktavlik medyandan kac dB yuksek; uzun surdugu oran.
# Gercek kayitta tepeler genis ve kisa, sentez cin / bip'te dar ve uzun suren cizgi. python ton_olc.py <proje> <olcum.csv>
import os, sys, csv, subprocess, numpy as np
P, CSV = sys.argv[1], sys.argv[2]
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
SR = 44100
satirlar = list(csv.DictReader(open(CSV, encoding="utf-8")))
sonuc = []
for r in satirlar:
    yol = os.path.join(P, r["dosya"])
    x = np.frombuffer(subprocess.run([FF, "-v", "error", "-i", yol, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout, "<f4")
    if len(x) < 4096:
        continue
    N = 4096; hop = 2048
    pen = np.hanning(N)
    kareler = [x[i:i + N] * pen for i in range(0, len(x) - N, hop)]
    if not kareler:
        continue
    S = np.abs(np.fft.rfft(np.array(kareler), axis=1))
    fr = np.fft.rfftfreq(N, 1 / SR)
    en = np.sqrt((np.array(kareler) ** 2).mean(axis=1))
    aktif = en > en.max() * 0.05
    S = S[aktif]
    bant = np.where((fr > 120) & (fr < 9000))[0]
    # her karede: tepe / yerel medyan (+-1/6 oktav)
    puanlar, hzler = [], []
    for s in S:
        b = s[bant]
        i = int(np.argmax(b)); f0 = fr[bant][i]
        lo, hi = f0 * 2 ** (-1 / 6), f0 * 2 ** (1 / 6)
        kom = s[(fr >= lo) & (fr <= hi)]
        puanlar.append(20 * np.log10(b[i] / max(np.median(kom), 1e-9))); hzler.append(f0)
    puanlar = np.array(puanlar); hzler = np.array(hzler)
    # ayni frekansta (+-3%) suren tonlu karelerin orani
    tonlu = puanlar > 18
    if tonlu.any():
        f_med = np.median(hzler[tonlu])
        sabit = (np.abs(hzler - f_med) < f_med * 0.03) & tonlu
        oran = sabit.mean()
    else:
        f_med, oran = 0, 0.0
    sonuc.append((r["dosya"], round(float(np.median(puanlar)), 1), round(float(oran), 2), int(f_med)))
sonuc.sort(key=lambda t: -t[2] * t[1])
with open(os.path.join(os.path.dirname(CSV), "ton.csv"), "w", newline="", encoding="utf-8") as fh:
    w = csv.writer(fh); w.writerow(["dosya", "tepe_yerel_db", "sabit_ton_orani", "ton_hz"]); w.writerows(sonuc)
for d, p, o, f in sonuc[:30]:
    print("%-60s yerel %5.1f dB  sabit ton %4.2f  @%5d Hz" % (d[-60:], p, o, f))
