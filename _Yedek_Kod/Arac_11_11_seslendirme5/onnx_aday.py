# bir satirin islenmis adaylarini (sira.json, son_sec4 sonrasi GPU yazisi var) eski ONNX Whisper ile de dener; iki modelde de
# hatasiz olan ilk adayi drama sirasina gore yazdirir. islemci. kullanim: python -I onnx_aday.py <cikti> <ad>
import json, os, sys
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac"))
import asr

sys.stdout.reconfigure(encoding="utf-8")
cikti, ad = sys.argv[1], sys.argv[2]
sira = json.load(open(os.path.join(cikti, "sira.json"), encoding="utf-8"))
s = sira[ad]
tan = asr.Tanima(os.path.join(B, "modeller", "whisper"))
ilk = None
for a in s["adaylar"]:
    x, sr = asr.oku_wav(os.path.join(cikti, "aday", f"{ad}__{a['n']}.wav"))
    yazi, lp = tan.yaz(x, sr)
    h = asr.hata_orani(s["metin"], yazi)
    a["onnx"] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3))
    g = a.get("islenmis", {}).get("hata")
    ok = h == 0 and g == 0
    if ok and ilk is None: ilk = a["n"]
    print(f"  #{a['n']:>3} drama {a['puan']:.2f} gpu {g} onnx {h:.2f} {'<- IKISI DE TAMAM' if ok else ''} | {yazi}", flush=True)
json.dump(sira, open(os.path.join(cikti, "sira.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("SECIM:", f"{ad}:{ilk}" if ilk is not None else "YOK")
