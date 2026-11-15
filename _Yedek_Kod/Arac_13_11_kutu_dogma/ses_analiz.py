import sys, os, subprocess
import numpy as np

FF = sys.argv[1]
OUT = sys.argv[2]
os.makedirs(OUT, exist_ok=True)

def oku(yol):
    ad = os.path.splitext(os.path.basename(yol))[0][:40]
    wav = os.path.join(OUT, ad + ".wav")
    subprocess.run([FF, "-y", "-loglevel", "error", "-i", yol, "-ac", "1", "-ar", "44100", "-f", "wav", wav], check=True)
    import wave
    w = wave.open(wav)
    x = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768
    return ad, x

for yol in sys.argv[3:]:
    ad, x = oku(yol)
    sr = 44100
    pen = int(0.01 * sr)
    zarf = np.array([np.sqrt(np.mean(x[i:i + pen] ** 2)) for i in range(0, len(x) - pen, pen)])
    tepe = np.max(np.abs(x))
    db = 20 * np.log10(zarf + 1e-6)
    # basliyan vuruslar: zarfin ani artisi
    ons = []
    for i in range(2, len(db)):
        if db[i] > -45 and db[i] - db[i - 2] > 9 and (not ons or i * 0.01 - ons[-1] > 0.06):
            ons.append(i * 0.01)
    # spektral merkez (kaba): 0.05 s pencerelerde
    print(f"{ad}: {len(x)/sr:.2f} sn, tepe {tepe:.2f}, rms {20*np.log10(np.sqrt(np.mean(x**2))+1e-9):.1f} dB")
    print("   vuruslar:", " ".join(f"{t:.2f}" for t in ons))
    seg = " ".join(f"{i*0.05:.2f}:{max(db[i*5:i*5+5]):.0f}" for i in range(int(len(db) / 5)))
    print("   zarf(dB/50ms):", seg)
