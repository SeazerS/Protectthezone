# secim 2. asama: islenmis adaylari whisper (ekran karti) ile yaziya dok, puan sirasiyla ilk harf hatasiz olani oyun klibi yap.
# kullanim: python son_sec.py <cikti klasoru>   (sira.json + aday/ -> <ad>.wav + rapor.json). ses calmaz.
import json, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu

sys.stdout.reconfigure(encoding="utf-8")
cikti = sys.argv[1]
sira = json.load(open(os.path.join(cikti, "sira.json"), encoding="utf-8"))
tan = asr_gpu.Tanima()
rapor, eksik = {}, []
for ad, s in sira.items():
    yollar = [os.path.join(cikti, "aday", f"{ad}__{a['n']}.wav") for a in s["adaylar"]]
    sonuc = tan.yaz([asr_gpu.oku(y) for y in yollar])
    secilen = None
    for a, y, (yazi, lp) in zip(s["adaylar"], yollar, sonuc):
        h = asr_gpu.hata_orani(s["metin"], yazi)
        a["islenmis"] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3))
        if h == 0 and secilen is None: secilen = (a, y)
    if secilen is None:
        eksik.append(ad); print(f"!! {ad}: islenmis hali tutan aday yok", flush=True); continue
    a, y = secilen
    shutil.copyfile(y, os.path.join(cikti, ad + ".wav"))
    rapor[ad] = dict(metin=s["metin"], karakter=s["karakter"], secilen=a["n"], puan=a["puan"], ayar=a["ayar"], ham=a["ham"],
                     islenmis=a["islenmis"], sure=a["sure"], sinirlama_db=a["sinirlama_db"], hatasiz_aday=f"{s['hatasiz']}/{s['toplam']}",
                     digerleri=[dict(n=b["n"], puan=b["puan"], islenmis=b.get("islenmis")) for b in s["adaylar"] if b is not a])
    print(f"{ad:18s} #{a['n']:>2} puan {a['puan']:.2f} lp {a['islenmis']['lp']:.2f} sure {a['sure']:.1f} | {a['islenmis']['yazi']}", flush=True)
json.dump(rapor, open(os.path.join(cikti, "rapor.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("EKSIK:", eksik, " secilen:", len(rapor))
