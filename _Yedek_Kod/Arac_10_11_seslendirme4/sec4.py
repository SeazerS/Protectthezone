# harf hatasiz adaylara AudioSet (AST) "Speech synthesizer" + nefes olasiligi ve DNSMOS ekler (islemci). ses calmaz.
# kullanim: python -I sec4.py <aday klasoru> <parca> <parca_say> [ad ...]
import glob, json, os, sys
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
os.cpu_count = lambda: 9
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.join(B, "balta_ses")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dnsmos, ses_sinifla
import satirlar4 as S

sys.stdout.reconfigure(encoding="utf-8")
kok, parca, parca_say = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
secili = set(sys.argv[4:])
sin = ses_sinifla.Siniflayici()
NEFES = ("Breathing", "Gasp", "Sigh", "Cough", "Pant", "Snort", "Sniff", "Throat clearing")
for i, s in enumerate(S.SATIRLAR):
    if i % parca_say != parca or (secili and s["ad"] not in secili): continue
    ad = s["ad"]
    yol_olc = os.path.join(kok, ad, "olcum.json")
    if not os.path.exists(yol_olc): continue
    olcum = json.load(open(yol_olc, encoding="utf-8"))
    degisti = False
    for n, r in olcum.items():
        if r["hata"] != 0 or "sentez" in r: continue
        x, sr, _ = ses_sinifla.wav_oku(os.path.join(kok, ad, f"{ad}__{n}.wav"))
        p = sin.olasilik([ses_sinifla.ozellik(x, sr)])[0]
        r["sentez"] = round(float(p[sin.etiket.index("Speech synthesizer")]), 4)
        r["nefes"] = round(max(float(p[sin.etiket.index(e)]) for e in NEFES), 4)
        r["ilk"] = sin.ilk(p, 3)
        r["sig"], r["bak"], r["ovr"] = [round(v, 3) for v in dnsmos.puan(x, sr)]
        degisti = True
        print(f"{ad} #{n} sentez {r['sentez']:.3f} nefes {r['nefes']:.3f} SIG {r['sig']:.2f} | {r['ilk'][0][0]}", flush=True)
    if degisti: json.dump(olcum, open(yol_olc, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
