# chatterbox cpu hiz olcumu: is parcacigi sayisi ve t3 / s3gen ayrimi. ses calmaz.
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
s3 = m.s3gen
asil = s3.inference
sure = {}


def sarili(*a, **k):
    t = time.time(); r = asil(*a, **k); sure["s3"] = time.time() - t; return r


s3.inference = sarili
print("flush_denormal", torch.set_flush_denormal(True), flush=True)
for n in [int(a) for a in sys.argv[1:]]:
    torch.set_num_threads(n)
    torch.manual_seed(1)
    t = time.time()
    wav = m.generate("Birinci dalga. İlk temas.", language_id="tr", exaggeration=0.5, cfg_weight=0.5)
    top = time.time() - t
    print(f"is parcacigi {n:2d}: toplam {top:5.1f} sn, s3gen {sure.get('s3', 0):5.1f} sn, ses {wav.shape[-1]/m.sr:.2f} sn", flush=True)
