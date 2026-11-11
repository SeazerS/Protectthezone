import json, glob, os, sys, importlib.util
sys.stdout.reconfigure(encoding="utf-8")
kok = sys.argv[1]
# asr_gpu'yu torch yuklemeden: sadece sade / hata_orani fonksiyonlari
kaynak = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "asr_gpu.py"), encoding="utf-8").read()
bas = kaynak.index("SIRA = {"); son = kaynak.index("def oku(")
ns = {"re": __import__("re")}; exec(kaynak[bas:son], ns)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import satirlar6 as S
metin = {s["ad"]: s["metin"] for s in S.SATIRLAR}
degisen = 0
for d in glob.glob(os.path.join(kok, "*", "olcum.json")):
    ad = os.path.basename(os.path.dirname(d)); o = json.load(open(d, encoding="utf-8"))
    for n, r in o.items():
        h = round(ns["hata_orani"](metin[ad], r["yazi"]), 3)
        if h != r["hata"]: print(f"{ad} #{n}: {r['hata']} -> {h} | {r['yazi']}"); r["hata"] = h; degisen += 1
    json.dump(o, open(d, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("degisen:", degisen)