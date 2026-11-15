import os, sys, glob
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac"))
import asr
sys.stdout.reconfigure(encoding="utf-8")
tan = asr.Tanima(os.path.join(B, "modeller", "whisper"))
for d in sys.argv[1:]:
    for y in sorted(glob.glob(os.path.join(d, "*.wav"))):
        x, sr = asr.oku_wav(y)
        yazi, lp = tan.yaz(x, sr)
        print("%-12s %-22s hata %.2f lp %.2f | %s" % (os.path.basename(d)[-14:], os.path.basename(y), asr.hata_orani("son ışık da sönecek", yazi), lp, yazi))
