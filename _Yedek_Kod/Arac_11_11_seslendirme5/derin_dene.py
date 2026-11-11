# probe klipleri uzerinde derinlestirme ayarlarini dener: once / sonra perde, aralik, yon degisimi, whisper hatasi. ses calmaz.
# kullanim: python derin_dene.py <cikti klasoru> <wav ...>
import json, os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu, drama, derin
import satirlar5 as S

sys.stdout.reconfigure(encoding="utf-8")
cikti = sys.argv[1]; wavlar = sys.argv[2:]
os.makedirs(cikti, exist_ok=True)
metin = {s["ad"]: s["metin"] for s in S.SATIRLAR}
AYARLAR = [("a", 100, 0.90, 1.0), ("b", 100, 0.90, 1.3), ("c", 104, 0.86, 1.3), ("d", 96, 0.92, 1.5)]   # ad, medyan Hz, formant, aralik
tan = asr_gpu.Tanima()
for w in wavlar:
    ad = os.path.basename(w).split("__")[1]
    x, sr = drama.oku(w)
    d0 = drama.olc(x, sr, drama.harf_sayisi(metin[ad]))
    print(f"{os.path.basename(w)[:48]:48s} once  f0 {d0['f0_med']:3d} aralik {d0['f0_aralik_st']:5.1f} yon/sn {d0['yon_degisim_sn']:.2f} sure {d0['sure']}")
    for ayad, med, fo, ar in AYARLAR:
        y = derin.derin(x, sr, med, fo, ar)
        y = y / (np.max(np.abs(y)) + 1e-9) * 0.89
        yol = os.path.join(cikti, os.path.basename(w)[:-4] + f"__{ayad}.wav")
        with wave.open(yol, "wb") as f:
            f.setnchannels(1); f.setsampwidth(2); f.setframerate(sr)
            f.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
        (yazi, lp), = tan.yaz([(y.astype(np.float32), sr)])
        h = asr_gpu.hata_orani(metin[ad], yazi)
        d1 = drama.olc(y.astype(np.float64), sr, drama.harf_sayisi(metin[ad]))
        print(f"   {ayad} (med {med}, formant {fo}, aralik x{ar}) sonra f0 {d1['f0_med']:3d} aralik {d1['f0_aralik_st']:5.1f} yon/sn {d1['yon_degisim_sn']:.2f} sure {d1['sure']} hata {h:.2f} | {yazi}")
