# chatterbox multilingual ilk deneme: model iner, varsayilan sesle bir satir uretir, wav yazar (ses calmaz)
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import numpy as np
import torch
torch.set_num_threads(max(1, (os.cpu_count() or 8) - 2))
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
import wave


def yaz(yol, x, sr):
    x = np.asarray(x, dtype=np.float64).reshape(-1)
    x = x / max(1e-9, np.max(np.abs(x))) * 0.9
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
t = time.time()
m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
print("yuklendi %.1f sn, sr %d" % (time.time() - t, m.sr), flush=True)
ref = sys.argv[2] if len(sys.argv) > 2 else None
for i, (metin, ex, cfg) in enumerate([("Birinci dalga. İlk temas. Savunma hattını tut.", 0.5, 0.5),
                                       ("Savunma kritik! Jeneratörü onar, hemen!", 0.8, 0.3)]):
    torch.manual_seed(1)
    t = time.time()
    wav = m.generate(metin, language_id="tr", audio_prompt_path=ref, exaggeration=ex, cfg_weight=cfg)
    x = wav.squeeze().cpu().numpy()
    yaz(os.path.join(cikti, f"dene_{i}.wav"), x, m.sr)
    print(f"{i}: {len(x)/m.sr:.2f} sn ses, {time.time()-t:.1f} sn surdu", flush=True)
