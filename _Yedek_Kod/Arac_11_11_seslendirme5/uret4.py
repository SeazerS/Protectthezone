# 4. tur aday uretimi: chatterbox (ekran karti), stil referanslari satirlar4.REFERANS. ses calmaz, wav yazar.
# kullanim: python uret4.py <cikti> <parca_no> <parca_say> [--ek <n>] [ad ...]    (--ek: ayar listesini tohum kaydirarak n kez daha)
import json, os, sys, time, wave
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "hf"))
import numpy as np
import torch
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import satirlar5 as S
from chatterbox.mtl_tts import ChatterboxMultilingualTTS


def tr_kucuk(s): return s.replace("İ", "i").replace("I", "ı").lower()


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


arg = sys.argv[1:]
ek, n0, ref_ozel = 0, 0, {}
if "--ek" in arg:
    i = arg.index("--ek"); ek = int(arg[i + 1]); del arg[i:i + 2]
# --n0 12: aday numaralari 12'den baslasin (ayni klasore ikinci set); --ref komuta=yol spiker=yol: referans degistir
if "--n0" in arg:
    i = arg.index("--n0"); n0 = int(arg[i + 1]); del arg[i:i + 2]
while "--ref" in arg:
    i = arg.index("--ref"); k, v = arg[i + 1].split("=", 1); ref_ozel[k] = v; del arg[i:i + 2]
# --say spiker=12 komuta=6: karakter basina ilk n ayar
sadece_ek = "--sadece-ek" in arg
if sadece_ek: arg.remove("--sadece-ek")
say = {}
while "--say" in arg:
    i = arg.index("--say"); k, v = arg[i + 1].split("=", 1); say[k] = int(v); del arg[i:i + 2]
cikti, parca, parca_say = arg[0], int(arg[1]), int(arg[2])
secili = set(arg[3:])
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
kosul = {}
satirlar = [s for s in S.SATIRLAR if not secili or s["ad"] in secili]
for i, s in enumerate(satirlar):
    if i % parca_say != parca: continue
    ad = s["ad"]
    d = os.path.join(cikti, ad); os.makedirs(d, exist_ok=True)
    kayit_yol = os.path.join(d, "adaylar.json")
    kayit = json.load(open(kayit_yol, encoding="utf-8")) if os.path.exists(kayit_yol) else []
    ref = ref_ozel.get(s["karakter"], S.REFERANS[s["karakter"]])
    ayarlar = list(s["ayarlar"])[:say.get(s["karakter"], len(s["ayarlar"]))]
    if ek:
        taban = len(ayarlar)
        for k in range(ek):
            for a in s["ayarlar"]:
                b = dict(a); b["tohum"] = a["tohum"] + 100 * (k + 1); ayarlar.append(b)
        if sadece_ek: ayarlar = ayarlar[taban:]     # sadece yeni tohumlar (eskiler zaten var)
    for n, a in enumerate(ayarlar, start=n0):
        yol = os.path.join(d, f"{ad}__{n}.wav")
        if os.path.exists(yol): continue
        if kosul.get("ref") != ref:
            m.prepare_conditionals(ref, exaggeration=a["ex"]); kosul["ref"] = ref
        metin = s["vurgulu"] if (a["vurgulu"] and s["vurgulu"]) else s["metin"]
        torch.manual_seed(a["tohum"])
        t = time.time()
        wav = m.generate(tr_kucuk(metin), language_id="tr", exaggeration=a["ex"], cfg_weight=a["cfg"], temperature=a["sicaklik"])
        x = wav.squeeze().cpu().numpy()
        yaz(yol, x, m.sr)
        kayit.append(dict(n=n, **a, metin=metin, ref=os.path.basename(ref), sure=round(len(x) / m.sr, 2), sn=round(time.time() - t, 1)))
        json.dump(kayit, open(kayit_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad} #{n} ex {a['ex']} cfg {a['cfg']} {'!' if a['vurgulu'] else '.'} -> {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
