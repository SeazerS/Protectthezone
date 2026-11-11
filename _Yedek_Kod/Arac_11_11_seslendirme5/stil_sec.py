# stil orneklerini olcer (whisper GPU harf hatasi, drama, AST sentez) ve her karakter icin en dramatik anlasilir konusmacinin
# orneklerinden 6-10 sn'lik stil referansi birlestirir -> referans/stil_<karakter>.wav. ses calmaz.
# kullanim: python stil_sec.py <stil klasoru> <referans klasoru> [--sadece-olc]
import glob, json, os, sys, wave
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "balta_ses")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr_gpu, drama, ses_sinifla

sys.stdout.reconfigure(encoding="utf-8")
kok, ref_klasor = sys.argv[1], sys.argv[2]
olc_yol = os.path.join(kok, "olcum.json")
olcum = json.load(open(olc_yol, encoding="utf-8")) if os.path.exists(olc_yol) else {}
dosyalar = sorted(glob.glob(os.path.join(kok, "*.wav")))
yeni = [d for d in dosyalar if os.path.basename(d) not in olcum]
if yeni:
    tan = asr_gpu.Tanima()
    for i in range(0, len(yeni), 8):
        parti = yeni[i:i + 8]
        dal = [asr_gpu.oku(w) for w in parti]
        for w, (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
            meta = json.load(open(w[:-4] + ".json", encoding="utf-8"))
            h = asr_gpu.hata_orani(meta["metin"], yazi)
            dr = drama.olc(x.astype(np.float64), sr, drama.harf_sayisi(meta["metin"]))
            olcum[os.path.basename(w)] = dict(meta, yazi=yazi, hata=round(h, 3), lp=round(lp, 3), drama=dr)
            print(f"{os.path.basename(w):48s} hata {h:.2f} aralik {dr['f0_aralik_st']:4.1f} yon/sn {dr['yon_degisim_sn']:.2f} hiz {dr['hiz']} | {yazi}", flush=True)
    json.dump(olcum, open(olc_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
if "--sadece-olc" in sys.argv: sys.exit(0)

# AST sentez olasiligi (islemci; onnxruntime bu ortamda yoksa atlanir)
try:
    sin = ses_sinifla.Siniflayici()
    for ad, r in olcum.items():
        if "sentez" in r: continue
        x, sr, _ = ses_sinifla.wav_oku(os.path.join(kok, ad))
        p = sin.olasilik([ses_sinifla.ozellik(x, sr)])[0]
        r["sentez"] = round(float(p[sin.etiket.index("Speech synthesizer")]), 4)
    json.dump(olcum, open(olc_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
except Exception as e:
    print("AST atlandi:", e)

for kar in ("spiker", "komuta"):
    aday = [(ad, r) for ad, r in olcum.items() if r["karakter"] == kar and r["hata"] <= 0.02 and r.get("sentez", 0) < 0.12]
    puan = lambda r: drama.puan(r["drama"]) - 6 * r.get("sentez", 0) - 20 * r["hata"]
    aday.sort(key=lambda ar: -puan(ar[1]))
    print(f"== {kar}: {len(aday)} uygun ornek")
    for ad, r in aday[:8]:
        print(f"   {puan(r):5.2f} {ad:48s} hata {r['hata']:.2f} sentez {r.get('sentez', 0):.3f} aralik {r['drama']['f0_aralik_st']:4.1f} yon/sn {r['drama']['yon_degisim_sn']:.2f}")
    if not aday: continue
    en_ref = aday[0][1]["ref"]
    secilen = [(ad, r) for ad, r in aday if r["ref"] == en_ref]
    parcalar, toplam = [], 0.0
    for ad, r in secilen:
        x, sr = asr_gpu.oku(os.path.join(kok, ad))
        if toplam + len(x) / sr > 10.0 and parcalar: break
        parcalar.append(x.astype(np.float64)); parcalar.append(np.zeros(int(0.25 * sr))); toplam += len(x) / sr + 0.25
        if toplam >= 6.0: break
    y = np.concatenate(parcalar)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.89
    yol = os.path.join(ref_klasor, f"stil_{kar}.wav")
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((y * 32767).astype("<i2").tobytes())
    print(f"   -> {yol}: {os.path.basename(en_ref)} konusmacisi, {len(parcalar)//2} ornek, {toplam:.1f} sn")
    json.dump(dict(ref=en_ref, ornekler=[ad for ad, _ in secilen[:len(parcalar)//2]]), open(yol[:-4] + ".json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
