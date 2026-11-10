# t3 agirligiyla tek adim matris carpimi neden yavas: gercek agirlik / kopya / is parcacigi
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import torch
import torch.nn.functional as F
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
w = m.t3.tfmr.layers[0].mlp.gate_proj.weight
print("agirlik", w.dtype, tuple(w.shape), "bitisik", w.is_contiguous(), "stride", w.stride(), "storage", type(w.untyped_storage()).__name__)
kopya = w.detach().clone().contiguous()
x = torch.randn(2, w.shape[1])
for n in (4, 8, 16, 24):
    torch.set_num_threads(n)
    for ad, ww in (("gercek", w), ("kopya", kopya)):
        with torch.inference_mode():
            for _ in range(20): F.linear(x, ww)
            t = time.time()
            for _ in range(200): F.linear(x, ww)
        print(f"is {n:2d} {ad:6s} {(time.time()-t)/200*1000:.3f} ms", flush=True)
