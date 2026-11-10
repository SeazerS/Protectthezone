# t3 (metin -> ses jetonu) adim basi sure ve en pahali islemler. s3gen atlanir. ses calmaz.
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

torch.set_num_threads(int(sys.argv[1]) if len(sys.argv) > 1 else 16)
m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
m.s3gen.inference = lambda *a, **k: (torch.zeros(1, 2400), None)
m.watermarker.apply_watermark = lambda w, sample_rate=None: w
tf = m.t3.tfmr
print("attn", getattr(tf.config, "_attn_implementation", "?"), "dtype", next(tf.parameters()).dtype)
from torch.profiler import profile, ProfilerActivity
torch.manual_seed(1)
with profile(activities=[ProfilerActivity.CPU]) as p:
    t = time.time(); m.generate("Birinci dalga. İlk temas.", language_id="tr"); print("t3 %.1f sn" % (time.time() - t))
print(p.key_averages().table(sort_by="self_cpu_time_total", row_limit=12))
