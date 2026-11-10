# kisik kalan satirlar icin: butun adaylari isleyip seviyeye en yakin olani secer, Whisper ile denetler, son klibi ve raporu gunceller.
# kullanim: python -I seviye_sec.py <son_klasor> <secim.json> <ad> [<ad> ...]   ses calmaz.
import json, os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr, sentez, isle2

sys.stdout.reconfigure(encoding="utf-8")
SON, SECIM = sys.argv[1], sys.argv[2]
secim = json.load(open(SECIM, encoding="utf-8")); kok = os.path.dirname(SECIM)
rapor_yol = os.path.join(SON, "rapor.json"); rapor = json.load(open(rapor_yol, encoding="utf-8"))
tan = asr.Tanima(os.path.join(sentez.KOK, "whisper"))
for ad in sys.argv[3:]:
    s = secim[ad]; hedef = -14.0 if s["karakter"] == "komuta" else -13.0
    adaylar = []
    for a in s["adaylar"]:
        if a["hata"] > 0: continue                      # ham hali kusursuz olmayan aday yok sayilir
        y = isle2.isle(os.path.join(kok, "ham", f"{ad}__{a['n']}.wav"), s["karakter"], ad)
        n = len(y) - (int(0.9 * isle2.SR) if s["karakter"] == "spiker" else 0)
        rms = 20 * np.log10(isle2.etkin_rms(y[:n]))
        adaylar.append((abs(rms - hedef), a["n"], y, rms, isle2.SINIRLAMA[ad]))
        print(f"  {ad} #{a['n']} rms {rms:6.1f}  sinir {isle2.SINIRLAMA[ad]}", flush=True)
    for fark, n_, y, rms, sn in sorted(adaylar, key=lambda t: t[0]):
        yazi, gv = tan.yaz(y, isle2.SR)
        h = asr.hata_orani(s["metin"], yazi)
        print(f"{ad} aday #{n_} rms {rms:.1f} -> hata {h:.2f} lp {gv:.2f} | {yazi}", flush=True)
        if h == 0:
            with wave.open(os.path.join(SON, ad + ".wav"), "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(isle2.SR)
                w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
            rapor[ad].update({"secilen": n_, "yazi": yazi, "hata": 0.0, "lp": round(gv, 3), "sure": round(len(y) / isle2.SR, 2),
                              "rms_db": round(float(rms), 1), "sinirlama_db": sn})
            print(f"  >> {ad}: #{n_} yazildi (rms {rms:.1f})", flush=True)
            break
json.dump(rapor, open(rapor_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
