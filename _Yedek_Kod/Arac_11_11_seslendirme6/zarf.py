import sys, wave, numpy as np, json, os
sys.stdout.reconfigure(encoding="utf-8")
kok = sys.argv[1]
rapor = json.load(open(os.path.join(kok, "rapor.json"), encoding="utf-8"))
for ad in sys.argv[2:]:
    w = wave.open(os.path.join(kok, ad + ".wav")); sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32768; w.close()
    h = int(0.05 * sr); n = len(x) // h
    db = np.array([20 * np.log10(np.sqrt(np.mean(x[i*h:(i+1)*h] ** 2)) + 1e-9) for i in range(n)])
    ust = db.max()
    s = "".join("#" if d > ust - 12 else ("+" if d > ust - 24 else ("." if d > ust - 40 else " ")) for d in db)
    print(f"{ad:18s} {len(x)/sr:4.1f}s n={rapor[ad]['secilen']:>3} |{s}|")