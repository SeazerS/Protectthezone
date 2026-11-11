# 6. tur konusmaci denemesi: aday GERCEK insan referanslariyla spiker + komuta deneme satirlari uretir, olcer (whisper + vurgu + drama + perde),
# referanslar arasi ses kimligi benzerligi. ses calmaz.  kullanim: python probe6.py <cikti> <ref_id ...>
import json, os, sys, time, wave
os.environ.setdefault("HF_HOME", r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\hf")
import numpy as np
import torch, librosa
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import drama, vurgu, asr_gpu
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

sys.stdout.reconfigure(encoding="utf-8")
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
KLASOR = os.path.join(B, "referans_ses", "fleurs_dev", "dev")
cikti = sys.argv[1]; refler = sys.argv[2:]
os.makedirs(cikti, exist_ok=True)
DENEME = [
    ("spiker", "Çifte öldürme!", 1.5, 0.3, 1),
    ("spiker", "Çifte öldürme!", 1.8, 0.2, 2),
    ("spiker", "Tam kafadan!", 1.35, 0.3, 3),
    ("komuta", "Son dalga! Cellat sahada! Geri adım yok, asker!", 1.05, 0.3, 4),
    ("komuta", "Savunma çöküyor! Jeneratörü onar, hemen!", 1.2, 0.3, 5),
]


def tr_kucuk(s): return s.replace("İ", "i").replace("I", "ı").lower()


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
gomu = {}
kayit = []
for r in refler:
    yol_ref = os.path.join(KLASOR, r + ".wav")
    y16, _ = librosa.load(yol_ref, sr=16000)
    gomu[r] = np.asarray(m.ve.embeds_from_wavs([y16], sample_rate=16000)).reshape(-1)
    for kar, metin, ex, cfg, tohum in DENEME:
        m.prepare_conditionals(yol_ref, exaggeration=ex)
        torch.manual_seed(tohum)
        t0 = time.time()
        w = m.generate(tr_kucuk(metin), language_id="tr", exaggeration=ex, cfg_weight=cfg, temperature=0.85).squeeze().cpu().numpy()
        ad = f"{r}__{kar}_{tohum}.wav"
        yaz(os.path.join(cikti, ad), w, m.sr)
        kayit.append(dict(ref=r, kar=kar, metin=metin, ex=ex, cfg=cfg, ad=ad))
        print(f"{r} {kar} ex {ex} -> {len(w)/m.sr:.2f} sn ({time.time()-t0:.1f} sn)", flush=True)
del m; torch.cuda.empty_cache()

tan = asr_gpu.Tanima()
for i in range(0, len(kayit), 8):
    parti = kayit[i:i + 8]
    dal = [asr_gpu.oku(os.path.join(cikti, k["ad"])) for k in parti]
    for k, (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
        d = drama.olc(x.astype(np.float64), sr, drama.harf_sayisi(k["metin"]))
        v = vurgu.olc(x, sr)
        k.update(yazi=yazi, hata=round(asr_gpu.hata_orani(k["metin"], yazi), 3), lp=round(lp, 3), drama=d, vurgu=v, puan=vurgu.puan(v, d, k["kar"]))
json.dump(kayit, open(os.path.join(cikti, "probe.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

# referans basina ozet
print("\nref                  spiker_puan komuta_puan hata_top f0_sp f0_ko")
for r in refler:
    ks = [k for k in kayit if k["ref"] == r]
    sp = [k["puan"] for k in ks if k["kar"] == "spiker" and k["hata"] == 0]
    ko = [k["puan"] for k in ks if k["kar"] == "komuta" and k["hata"] == 0]
    f0s = [k["drama"]["f0_med"] for k in ks if k["kar"] == "spiker"]; f0k = [k["drama"]["f0_med"] for k in ks if k["kar"] == "komuta"]
    print(f"{r:22s} {np.mean(sp) if sp else -9:9.2f} ({len(sp)}/3) {np.mean(ko) if ko else -9:7.2f} ({len(ko)}/2) {sum(k['hata'] for k in ks):6.2f} {np.mean(f0s):5.0f} {np.mean(f0k):5.0f}")
for k in kayit:
    print(f"   {k['ad']:44s} hata {k['hata']:.2f} puan {k['puan']:5.2f} tepe_std {k['vurgu']['tepe_std_db']:4.1f} fark {k['vurgu']['tepe_fark_db']:4.1f} atak {k['vurgu']['atak_ms']:5.0f} f0 {k['drama']['f0_med']} | {k['yazi']}")
G = np.array([gomu[r] / np.linalg.norm(gomu[r]) for r in refler])
print("\nbenzerlik matrisi (ses kimligi):")
for i, r in enumerate(refler):
    print(f"{r[:10]:10s} " + " ".join(f"{G[i] @ G[j]:.2f}" for j in range(len(refler))))
