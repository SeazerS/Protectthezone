# s3gen'in neresi yavas: torch profiler ilk 15 islem. ses calmaz.
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

torch.set_num_threads(16)
m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
s3 = m.s3gen
asil = s3.inference
yakala = {}


def sarili(*a, **k):
    yakala["a"], yakala["k"] = a, k
    return asil(*a, **k)


s3.inference = sarili
torch.manual_seed(1)
m.generate("Birinci dalga. İlk temas.", language_id="tr")
a, k = yakala["a"], yakala["k"]
print({n: (tuple(v.shape) if hasattr(v, "shape") else type(v).__name__) for n, v in k.items()}, [tuple(x.shape) for x in a if hasattr(x, "shape")])
from torch.profiler import profile, ProfilerActivity
with torch.inference_mode():
    with profile(activities=[ProfilerActivity.CPU]) as p:
        t = time.time(); asil(*a, **k); print("s3gen %.1f sn" % (time.time() - t))
print(p.key_averages().table(sort_by="self_cpu_time_total", row_limit=15))
