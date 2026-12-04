# -*- coding: utf-8 -*-
# ses_uret_keles.py duzeltmesi: kuyrukta 100 Hz ugultu cizgisi ve ikinci atisin blibi, sekmenin kesik sonu, kovan kaydindaki 7.2 kHz cizgi
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ses_uret_keles.py")
s = io.open(p, encoding="utf-8").read()
def degis(a, b):
    global s
    assert s.count(a) == 1, a[:50]
    s = s.replace(a, b)
degis("koy(y, suz(atis, 90, ust) * r.uniform(0.85, 1.0), d, k)", "koy(y, suz(atis, 140, ust) * r.uniform(0.85, 1.0), d, k)")
degis("gk = suz(dilim(uzak, gercek_bas, 1.15, 0.06, 0.35), 80, 2400)", "gk = suz(dilim(uzak, gercek_bas, gercek_sure, 0.06, 0.3), 150, 2400)")
degis("def kuyruk(gecikme, kazanc, gercek_bas, tohum):", "def kuyruk(gecikme, kazanc, gercek_bas, gercek_sure, tohum):")
degis("[0.46, 0.36, 0.27, 0.19, 0.12, 0.07], 0.32, 11)", "[0.46, 0.36, 0.27, 0.19, 0.12, 0.07], 0.32, 0.95, 11)")
degis("[0.42, 0.33, 0.25, 0.17, 0.11, 0.06], 2.43, 12)", "[0.42, 0.33, 0.25, 0.17, 0.11, 0.06], 2.43, 1.1, 12)")
degis("    return cik * np.exp(-t / tau) * np.minimum(t / 0.012, 1.0) * titrek\n",
      "    son = np.clip((sure - t) / 0.15, 0.0, 1.0)\n    return cik * np.exp(-t / tau) * np.minimum(t / 0.012, 1.0) * titrek * (0.5 - 0.5 * np.cos(np.pi * son))\n")
degis("# ---------------------------------------------------------------- kovan sekmeleri (çınlama kısa)\n",
      "# ---------------------------------------------------------------- kovan sekmeleri (çınlama kısa)\n"
      "def centik(x, merkez, oran=0.02):\n"
      "    # KovanDusmeSesi kaydinin tamaminda 7.2 kHz sabit cizgi var (kayit hatasi, 'cin' gibi): dar bantta sifirla\n"
      "    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)\n"
      "    for m in merkez:\n"
      "        X *= 1 - np.exp(-0.5 * ((f - m) / (m * oran)) ** 2)\n"
      "    return np.fft.irfft(X, len(x))\n\n\n")
degis("    y = suz(y, 400, 12000) * zarf(len(y), 0.04)\n", "    y = suz(centik(y, [7213, 10820, 14426]), 400, 12000) * zarf(len(y), 0.04)\n")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("yama_ses1 tamam")
