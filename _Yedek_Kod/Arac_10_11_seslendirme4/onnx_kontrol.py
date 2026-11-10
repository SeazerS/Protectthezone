# ikinci denetim (islemci): son klipleri eski ONNX Whisper ile yaziya doker, rapor.json'a "onnx" yazar, tutmayanlari listeler. ses calmaz.
# kullanim: python -I onnx_kontrol.py <cikti klasoru> [ad ...]
import json, os, sys
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac"))
import asr

sys.stdout.reconfigure(encoding="utf-8")
cikti = sys.argv[1]
secili = set(sys.argv[2:])
yol = os.path.join(cikti, "rapor.json")
rapor = json.load(open(yol, encoding="utf-8"))
tan = asr.Tanima(os.path.join(B, "modeller", "whisper"))
hatali = []
for ad, r in rapor.items():
    if secili and ad not in secili: continue
    x, sr = asr.oku_wav(os.path.join(cikti, ad + ".wav"))
    yazi, lp = tan.yaz(x, sr)
    h = asr.hata_orani(r["metin"], yazi)
    r["onnx"] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3))
    if h > 0: hatali.append(ad)
    print(f"{ad:18s} {'TAMAM' if h == 0 else 'HATA '} hata {h:.2f} lp {lp:.2f} | {yazi}", flush=True)
json.dump(rapor, open(yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ONNX HATALI:", hatali)
