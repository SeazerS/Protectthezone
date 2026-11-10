# isleme zinciri denemesi: verilen ham wav'lari spiker / komuta zincirinden gecirip yazar (whisper denetimi ayri). ses calmaz.
# kullanim: python -I isle_dene.py <cikti> <karakter> <ham.wav ...>
import os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import isle4

cikti, kar = sys.argv[1], sys.argv[2]
os.makedirs(cikti, exist_ok=True)
for h in sys.argv[3:]:
    ad = os.path.basename(h)[:-4]
    y = isle4.isle(h, kar, ad)
    yol = os.path.join(cikti, f"{kar}_{ad}.wav")
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(isle4.SR)
        w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
    print(f"{yol} {len(y)/isle4.SR:.2f} sn tepe {20*np.log10(np.max(np.abs(y))+1e-9):.1f} dB rms {20*np.log10(isle4.I.etkin_rms(y)):.1f} dB sinir {isle4.I.SINIRLAMA.get(ad)}")
