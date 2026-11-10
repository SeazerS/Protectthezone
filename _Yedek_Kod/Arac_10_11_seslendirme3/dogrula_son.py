# son klipleri whisper (ekran karti) ile metinle karsilastirir, sonucu rapor.json'a "dogrulama" olarak yazar. ses calmaz.
# istege bagli degistirme: python dogrula_son.py <cikti> [<ek klasor> ad:n ad:n ...]  (ek klasordeki islenmis aday son klibin yerine gecer)
import json, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu

sys.stdout.reconfigure(encoding="utf-8")
cikti = sys.argv[1]
yol = os.path.join(cikti, "rapor.json")
rapor = json.load(open(yol, encoding="utf-8"))
if len(sys.argv) > 3:
    ek = sys.argv[2]
    sira = json.load(open(os.path.join(ek, "sira.json"), encoding="utf-8"))
    for parca in sys.argv[3:]:
        ad, n = parca.split(":")
        a = next(x for x in sira[ad]["adaylar"] if x["n"] == n)
        shutil.copyfile(os.path.join(ek, "aday", f"{ad}__{n}.wav"), os.path.join(cikti, ad + ".wav"))
        eski = rapor[ad]["secilen"]
        rapor[ad].update(secilen=n, puan=a["puan"], ayar=a["ayar"], ham=a["ham"], sure=a["sure"], sinirlama_db=a["sinirlama_db"], islenmis=None,
                         degisiklik=f"ilk secim #{eski} onnx whisper'da hatali cikti; iki modelde de tutan #{n}")
        print(f"{ad}: #{eski} -> #{n}")
tan = asr_gpu.Tanima()
adlar = sorted(rapor)
hatali = []
for i in range(0, len(adlar), 8):
    parti = adlar[i:i + 8]
    dal = [asr_gpu.oku(os.path.join(cikti, ad + ".wav")) for ad in parti]
    for ad, (yazi, lp) in zip(parti, tan.yaz(dal)):
        h = asr_gpu.hata_orani(rapor[ad]["metin"], yazi)
        rapor[ad]["dogrulama"] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3))
        if h > 0: hatali.append(ad)
        print(f"{ad:18s} hata {h:.2f} lp {lp:.2f} | {yazi}", flush=True)
json.dump(rapor, open(yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("HATALI:", hatali, " toplam", len(adlar))
