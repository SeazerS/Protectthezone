import json, os, sys
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac"))
import asr
sys.stdout.reconfigure(encoding="utf-8")
kok, ad, metin = sys.argv[1], sys.argv[2], sys.argv[3]
sira = json.load(open(os.path.join(kok, "sira.json"), encoding="utf-8"))[ad]
tan = asr.Tanima(os.path.join(B, "modeller", "whisper"))
for a in sira["adaylar"]:
    x, sr = asr.oku_wav(os.path.join(kok, "aday", f"{ad}__{a['n']}.wav"))
    yazi, lp = tan.yaz(x, sr)
    gpu = a.get("islenmis", {})
    print(f"#{a['n']:>3} puan {a['puan']:6.2f} | GPU: {gpu.get('yazi','-')} (hata {gpu.get('hata','-')}) | ONNX: {yazi} (hata {asr.hata_orani(metin, yazi):.2f})")