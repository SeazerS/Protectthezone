# stil onyuklemesi: her referans konusmacidan yuksek duyguyla (ex 1.3-2.0) dramatik ornekler uretir; en anlasilir + en dramatik
# olanlar yeni stil referansi olacak. ses calmaz. kullanim: python stil_uret.py <cikti> <parca> <parca_say> <ref1.wav> [ref2 ...]
import json, os, sys, time, wave
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "hf"))
import numpy as np
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

METIN = {
    "spiker": "Bu bir katliam! Artık durdurulamaz! Tek kişilik ordu! Tam kafadan!",
    "komuta": "Savunma kritik! Jeneratörü onar, hemen! Sürü çağırdı, arkanı kolla! Cellat çıldırdı, durdur onu!",
}
AYAR = [(1.3, 0.25, 0), (1.6, 0.25, 0), (2.0, 0.25, 0), (1.3, 0.2, 1), (1.6, 0.3, 1), (2.0, 0.2, 1)]


def tr_kucuk(s): return s.replace("İ", "i").replace("I", "ı").lower()


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


cikti, parca, parca_say = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
refler = sys.argv[4:]
os.makedirs(cikti, exist_ok=True)
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
isler = [(r, k, a) for r in refler for k in METIN for a in AYAR]
for i, (ref, kar, (ex, cfg, tohum)) in enumerate(isler):
    if i % parca_say != parca: continue
    kisa = os.path.basename(ref)[:-4][:8]
    yol = os.path.join(cikti, f"{kisa}_{kar}_ex{ex}_cfg{cfg}_t{tohum}.wav")
    if os.path.exists(yol): continue
    m.prepare_conditionals(ref, exaggeration=ex)
    torch.manual_seed(tohum)
    t = time.time()
    wav = m.generate(tr_kucuk(METIN[kar]), language_id="tr", exaggeration=ex, cfg_weight=cfg, temperature=0.8)
    x = wav.squeeze().cpu().numpy()
    yaz(yol, x, m.sr)
    json.dump(dict(ref=ref, karakter=kar, ex=ex, cfg=cfg, tohum=tohum, metin=METIN[kar], sure=round(len(x) / m.sr, 2)), open(yol[:-4] + ".json", "w", encoding="utf-8"), ensure_ascii=False)
    print(f"{os.path.basename(yol)} {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
