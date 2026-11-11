# secim 2. asama: islenmis adaylari whisper (ekran karti) ile dogrular, drama sirasiyla ilk harf hatasiz olani son klip yapar.
# istege bagli degistirme: python son_sec4.py <cikti> [ad:n ...]   (verilen ad icin o aday zorlanir). ses calmaz.
import json, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu

sys.stdout.reconfigure(encoding="utf-8")
cikti = sys.argv[1]
arg = sys.argv[2:]
sadece = set()
if "--sadece" in arg:   # sadece bu satirlar (virgulle)
    i = arg.index("--sadece"); sadece = set(arg[i + 1].split(",")); del arg[i:i + 2]
zorla = dict(p.split(":") for p in arg)
sira_tum = json.load(open(os.path.join(cikti, "sira.json"), encoding="utf-8"))
sira = {k: v for k, v in sira_tum.items() if not sadece or k in sadece}
rapor_yol = os.path.join(cikti, "rapor.json")
rapor = json.load(open(rapor_yol, encoding="utf-8")) if os.path.exists(rapor_yol) else {}
tan = asr_gpu.Tanima()
eksik = []
for ad, s in sira.items():
    adaylar = s["adaylar"]
    if ad in zorla: adaylar = [a for a in adaylar if a["n"] == zorla[ad]] + [a for a in adaylar if a["n"] != zorla[ad]]
    if not adaylar: eksik.append(ad); print(f"!! {ad}: uygun aday yok"); continue
    yollar = [os.path.join(cikti, "aday", f"{ad}__{a['n']}.wav") for a in adaylar]
    sonuc = tan.yaz([asr_gpu.oku(y) for y in yollar])
    secilen = None
    for a, y, (yazi, lp) in zip(adaylar, yollar, sonuc):
        h = asr_gpu.hata_orani(s["metin"], yazi)
        a["islenmis"] = dict(yazi=yazi, hata=round(h, 3), lp=round(lp, 3))
        if h == 0 and secilen is None: secilen = (a, y)
    if secilen is None:
        eksik.append(ad); print(f"!! {ad}: islenmis hali tutan aday yok: " + " / ".join(a['islenmis']['yazi'] for a in adaylar), flush=True); continue
    a, y = secilen
    shutil.copyfile(y, os.path.join(cikti, ad + ".wav"))
    rapor[ad] = dict(metin=s["metin"], karakter=s["karakter"], secilen=a["n"], drama_puan=a["puan"], ayar=a["ayar"], ham=a["ham"], islenmis=a["islenmis"],
                     sure=a["sure"], sinirlama_db=a["sinirlama_db"], uygun_aday=f"{s['uygun']}/{s['toplam']}",
                     digerleri=[dict(n=b["n"], puan=b["puan"], islenmis=b.get("islenmis")) for b in adaylar if b is not a])
    print(f"{ad:18s} #{a['n']:>2} drama {a['puan']:.2f} ex {a['ayar']['ex']} cfg {a['ayar']['cfg']} sure {a['sure']:.1f} | {a['islenmis']['yazi']}", flush=True)
json.dump(rapor, open(rapor_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
json.dump(sira_tum, open(os.path.join(cikti, "sira.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)   # islenmis yazilar kalsin
print("EKSIK:", eksik, " secilen:", len(rapor))
