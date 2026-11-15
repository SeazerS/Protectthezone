# boss sozu adaylarini olc: whisper (gpu) yazisi + harf hatasi, sure, perde. ses calmaz.
# kullanim: python olc.py <aday klasoru | wav ...>
import glob, json, os, sys
os.environ.setdefault("HF_HOME", r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\hf")
os.environ.setdefault("HF_HUB_OFFLINE", "1")
sys.path.insert(0, r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_11_11_seslendirme6")
import numpy as np
import parselmouth
from asr_gpu import Tanima, hata_orani, oku

sys.stdout.reconfigure(encoding="utf-8")
METIN = "son ışık da sönecek"
yollar = []
for a in sys.argv[1:]:
    yollar += sorted(glob.glob(os.path.join(a, "*.wav"))) if os.path.isdir(a) else [a]
tan = Tanima()
sonuc = []
for i in range(0, len(yollar), 8):
    parti = yollar[i:i + 8]
    dal = [oku(y) for y in parti]
    for y, (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
        p = parselmouth.Sound(x, sampling_frequency=sr).to_pitch(pitch_floor=50, pitch_ceiling=300)
        f = p.selected_array["frequency"]; f = f[f > 0]
        e = np.convolve(np.abs(x), np.ones(sr // 50) / (sr // 50), mode="same")
        dolu = np.where(e > 0.05 * e.max())[0]
        konusma = (dolu[-1] - dolu[0]) / sr if len(dolu) else 0
        sonuc.append(dict(ad=os.path.basename(y)[:-4], yazi=yazi, hata=round(hata_orani(METIN, yazi), 3), lp=round(lp, 3),
                          sure=round(len(x) / sr, 2), konusma=round(konusma, 2), perde=round(float(np.median(f)), 1) if len(f) else 0))
sonuc.sort(key=lambda s: (s["hata"], -s["lp"]))
for s in sonuc:
    print("%-34s hata %.2f lp %6.3f sure %.2f konusma %.2f perde %5.1f | %s" % (s["ad"], s["hata"], s["lp"], s["sure"], s["konusma"], s["perde"], s["yazi"]))
json.dump(sonuc, open(os.path.join(os.path.dirname(yollar[0]), "olcum.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
