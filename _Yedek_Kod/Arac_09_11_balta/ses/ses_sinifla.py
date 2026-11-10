# AudioSet siniflandirici (AST, Xenova/ast-finetuned-audioset-10-10-0.4593 ONNX): on isleme tamamen numpy.
# HF ASTFeatureExtractor + torchaudio kaldi.fbank (hanning, 128 mel, 25/10 ms, on vurgu 0.97, DC sil, dither yok) kopyasi.
# Kullanim: python -I ses_sinifla.py a.wav b.wav ... [--top 5] [--pencere povey]
import sys, os, json, math, struct
import numpy as np

KLASOR = os.path.dirname(os.path.abspath(__file__))
MODEL_KLASOR = os.path.join(os.path.dirname(KLASOR), "modeller", "ast")
EPS32 = float(np.finfo(np.float32).eps)  # torchaudio _get_epsilon

# hedef etiketler (AudioSet adlariyla; "Punch", "Snap", "Metal", "Anvil", "Sword" AudioSet'te yok)
ET_HEDEF = ["Chop", "Thump, thud", "Slap, smack", "Squish", "Whack, thwack", "Smash, crash", "Splash, splatter"]
HEDEF = {
    "savur": (["Whoosh, swoosh, swish"], ["Whip", "Arrow", "Flap"]),
    "et": (ET_HEDEF, []),
    "kemik": (ET_HEDEF + ["Crack", "Crushing", "Breaking"], ["Crunch", "Splinter"]),
    "duvar": (["Clang", "Ding", "Chink, clink", "Hammer", "Smash, crash"], []),
    "cek": (["Scrape", "Rustle", "Chink, clink", "Jingle, tinkle", "Zipper (clothing)", "Sliding door", "Whoosh, swoosh, swish"],
            ["Keys jangling", "Rub", "Crumpling, crinkling", "Cutlery, silverware", "Scissors", "Clatter", "Scratch"]),
}
YASAK_ILK = {
    "savur": ["Wind noise (microphone)", "Wind", "White noise", "Pink noise", "Noise", "Static", "Hiss"],
    "et": ["Gunshot, gunfire", "Explosion", "Fart"],
    "kemik": ["Gunshot, gunfire", "Explosion", "Fart"],
    "duvar": ["Gunshot, gunfire", "Explosion", "Bell", "Church bell"],
    "cek": ["Music", "Speech", "Beep, bleep"],
}
DIZI_ARALIK = [0.0, 0.9, 2.15, 2.95, 4.05, 5.45, 6.4, 7.6, 8.45, 9.3]
DIZI_KAZANC_DB = [0.0, -2.0, -1.0, -3.0, 0.0, -1.5, -2.5, -0.5, -2.0, -1.0]


def dizi_yap(y, sr=44100, toplam=10.0):
    # ikincil kontrol: ayni klip oyundaki gibi duzensiz araliklarla 10 sn (esit aralik "davul makinesi" sanilir)
    d = np.zeros(int(toplam * sr))
    for bas, kz in zip(DIZI_ARALIK, DIZI_KAZANC_DB):
        i = int(bas * sr)
        m = min(len(y), len(d) - i)
        if m > 0: d[i:i + m] += y[:m] * 10 ** (kz / 20)
    return d


def tur_bul(ad):
    for on, tur in (("balta_agir_savur", "savur"), ("balta_savur", "savur"), ("balta_et", "et"), ("balta_kemik", "kemik"),
                    ("balta_duvar", "duvar"), ("balta_cek", "cek")):
        if ad.startswith(on): return tur
    return None


def wav_oku(yol):
    with open(yol, "rb") as f:
        veri = f.read()
    if veri[:4] != b"RIFF" or veri[8:12] != b"WAVE":
        raise ValueError("RIFF/WAVE degil: " + yol)
    i, fmt, data = 12, None, None
    while i + 8 <= len(veri):
        cid = veri[i:i + 4]
        boy = struct.unpack("<I", veri[i + 4:i + 8])[0]
        govde = veri[i + 8:i + 8 + boy]
        if cid == b"fmt ": fmt = govde
        elif cid == b"data": data = govde
        i += 8 + boy + (boy & 1)
    etiket, kanal, sr, _, _, bit = struct.unpack("<HHIIHH", fmt[:16])
    gercek = etiket
    if etiket == 0xFFFE and len(fmt) >= 26:
        gercek = struct.unpack("<H", fmt[24:26])[0]
    if gercek == 1 and bit == 16:
        x = np.frombuffer(data[:len(data) // 2 * 2], "<i2").astype(np.float64) / 32768.0
    elif gercek == 1 and bit == 24:
        b = np.frombuffer(data[:len(data) // 3 * 3], np.uint8).reshape(-1, 3).astype(np.int32)
        v = b[:, 0] | (b[:, 1] << 8) | (b[:, 2] << 16)
        v = np.where(v >= 1 << 23, v - (1 << 24), v)
        x = v.astype(np.float64) / float(1 << 23)
    elif gercek == 1 and bit == 32:
        x = np.frombuffer(data[:len(data) // 4 * 4], "<i4").astype(np.float64) / 2.0 ** 31
    elif gercek == 1 and bit == 8:
        x = (np.frombuffer(data, np.uint8).astype(np.float64) - 128.0) / 128.0
    elif gercek == 3 and bit == 32:
        x = np.frombuffer(data[:len(data) // 4 * 4], "<f4").astype(np.float64)
    elif gercek == 3 and bit == 64:
        x = np.frombuffer(data[:len(data) // 8 * 8], "<f8").astype(np.float64)
    else:
        raise ValueError(f"desteklenmeyen bicim {etiket}/{gercek} {bit} bit")
    x = x[:len(x) // kanal * kanal].reshape(-1, kanal).mean(axis=1)
    return x, sr, {"bicim": "PCM" if gercek == 1 else "float", "etiket": etiket, "kanal": kanal, "sr": sr, "bit": bit}


def yeniden_ornekle(x, sr_in, sr_out=16000, lpw=6, rolloff=0.99):
    # torchaudio.functional.resample (sinc_interp_hann) birebir
    if sr_in == sr_out:
        return x.astype(np.float64)
    g = math.gcd(int(sr_in), int(sr_out))
    o, n = int(sr_in) // g, int(sr_out) // g
    taban = min(o, n) * rolloff
    gen = math.ceil(lpw * o / taban)
    idx = np.arange(-gen, gen + o, dtype=np.float64)[None, :] / o
    t = np.arange(0, -n, -1, dtype=np.float64)[:, None] / n + idx
    t *= taban
    t = np.clip(t, -lpw, lpw)
    pen = np.cos(t * math.pi / lpw / 2) ** 2
    t *= math.pi
    with np.errstate(divide="ignore", invalid="ignore"):
        ker = np.where(t == 0, 1.0, np.sin(t) / t)
    ker *= pen * (taban / o)
    L = ker.shape[1]
    xp = np.pad(x.astype(np.float64), (gen, gen + o))
    kare = (len(xp) - L) // o + 1
    cer = np.lib.stride_tricks.as_strided(xp, shape=(kare, L), strides=(xp.strides[0] * o, xp.strides[0]))
    y = (cer @ ker.T).reshape(-1)
    hedef = int(math.ceil(n * len(x) / o))
    return y[:hedef]


def _mel_bankasi(nbin=128, pad=512, sr=16000, alt=20.0, ust=0.0):
    nfft = pad // 2
    nyq = 0.5 * sr
    if ust <= 0.0: ust += nyq
    gen = sr / pad
    mel = lambda f: 1127.0 * np.log(1.0 + np.asarray(f, dtype=np.float64) / 700.0)
    ml, mh = mel(alt), mel(ust)
    d = (mh - ml) / (nbin + 1)
    b = np.arange(nbin, dtype=np.float64)[:, None]
    sol, mer, sag = ml + b * d, ml + (b + 1.0) * d, ml + (b + 2.0) * d
    m = mel(gen * np.arange(nfft, dtype=np.float64))[None, :]
    yuk = (m - sol) / (mer - sol)
    ini = (sag - m) / (sag - mer)
    banka = np.maximum(0.0, np.minimum(yuk, ini))
    return np.pad(banka, ((0, 0), (0, 1)))  # Nyquist sutunu sifir


_BANKA = _mel_bankasi()


def kaldi_fbank(x16, pencere="hanning"):
    ws, sh, pad = 400, 160, 512
    if len(x16) < ws:
        return np.zeros((0, 128))
    m = 1 + (len(x16) - ws) // sh
    x16 = np.ascontiguousarray(x16, dtype=np.float64)
    cer = np.lib.stride_tricks.as_strided(x16, shape=(m, ws), strides=(x16.strides[0] * sh, x16.strides[0])).copy()
    cer -= cer.mean(axis=1, keepdims=True)
    onceki = np.concatenate([cer[:, :1], cer[:, :-1]], axis=1)
    cer = cer - 0.97 * onceki
    n = np.arange(ws)
    hann = 0.5 - 0.5 * np.cos(2 * np.pi * n / (ws - 1))
    w = hann ** 0.85 if pencere == "povey" else hann
    cer *= w[None, :]
    spek = np.abs(np.fft.rfft(cer, n=pad, axis=1)) ** 2
    mel = spek @ _BANKA.T
    return np.log(np.maximum(mel, EPS32))


def ozellik(x, sr, pencere="hanning", mod="hf"):
    # mod "hf": HF ile ayni (fbank sifirla doldurulur, sonra normalize)
    x16 = yeniden_ornekle(x, sr, 16000).astype(np.float32).astype(np.float64)
    fb = kaldi_fbank(x16, pencere)
    if fb.shape[0] < 1024:
        fb = np.pad(fb, ((0, 1024 - fb.shape[0]), (0, 0)))
    else:
        fb = fb[:1024]
    return ((fb - (-4.2677393)) / (4.5689974 * 2)).astype(np.float32)


class Siniflayici:
    def __init__(self, model="model.onnx"):
        import onnxruntime as ort
        with open(os.path.join(MODEL_KLASOR, "config.json"), encoding="utf-8") as f:
            cfg = json.load(f)
        self.etiket = [cfg["id2label"][str(i)] for i in range(len(cfg["id2label"]))]
        so = ort.SessionOptions()
        so.intra_op_num_threads = 16
        self.ses = ort.InferenceSession(os.path.join(MODEL_KLASOR, model), sess_options=so, providers=["CPUExecutionProvider"])

    def olasilik(self, ozellikler, parti=4):
        cikis = []
        for i in range(0, len(ozellikler), parti):
            g = np.stack(ozellikler[i:i + parti]).astype(np.float32)
            lo = self.ses.run(["logits"], {"input_values": g})[0].astype(np.float64)
            cikis.append(1.0 / (1.0 + np.exp(-lo)))
        return np.concatenate(cikis, axis=0)

    def ilk(self, p, k=5):
        s = np.argsort(-p)[:k]
        return [(self.etiket[i], round(float(p[i]), 4)) for i in s]

    def sira(self, p, ad):
        i = self.etiket.index(ad)
        return int(np.sum(p > p[i])) + 1, float(p[i])


def istatistik(x, sr):
    a = np.abs(x)
    tepe = float(a.max()) if len(x) else 0.0
    rms = float(np.sqrt(np.mean(x ** 2))) if len(x) else 0.0
    db = lambda v: round(20 * math.log10(max(v, 1e-12)), 2)
    # en yuksek enerjili 50 ms penceresinin spektral agirlik merkezi (genlik spektrumu, Hann)
    w = int(round(0.05 * sr))
    e = np.cumsum(np.concatenate([[0.0], x ** 2]))
    if len(x) > w:
        en = e[w:] - e[:-w]
        b = int(np.argmax(en))
    else:
        b, w = 0, len(x)
    par = x[b:b + w] * np.hanning(w)
    S = np.abs(np.fft.rfft(par, n=max(4096, w)))
    f = np.fft.rfftfreq(max(4096, w), 1.0 / sr)
    merkez = float(np.sum(f * S) / (np.sum(S) + 1e-12))
    # 100 ms kayan RMS'in en buyugu (kisa klipler icin daha adil yukseklik olcusu)
    w1 = int(round(0.1 * sr))
    if len(x) > w1:
        r100 = math.sqrt(float(np.max(e[w1:] - e[:-w1])) / w1)
    else:
        r100 = rms
    # 20 ms RMS zarfinin tepe zamani (oran olarak)
    w2 = int(round(0.02 * sr))
    if len(x) > w2:
        z = (e[w2:] - e[:-w2])
        zt = (int(np.argmax(z)) + w2 / 2) / sr
    else:
        zt = 0.0
    # basta sessizlik: tepe -40 dB esigini ilk gecis
    ilk = np.nonzero(a > tepe * 0.01)[0]
    # sonum: 10 ms RMS zarfi tepesinden 40 dB asagi son kez inis (tepe sonrasi)
    w3 = int(round(0.01 * sr))
    sonum = None
    if len(x) > w3:
        z3 = np.sqrt((e[w3:] - e[:-w3]) / w3)
        i3 = int(np.argmax(z3))
        ust = np.nonzero(z3[i3:] > z3[i3] * 0.01)[0]
        sonum = round((ust[-1] + w3) / sr, 4) if len(ust) else 0.0
    # bant enerjileri (tum klip, yuzde)
    X = np.abs(np.fft.rfft(x)) ** 2
    fx = np.fft.rfftfreq(len(x), 1.0 / sr)
    sinirlar = [0, 150, 300, 500, 1000, 2000, 3500, 6000, sr / 2 + 1]
    top = float(X.sum()) + 1e-20
    bant = {f"{int(sinirlar[i])}-{int(sinirlar[i + 1]) if i < len(sinirlar) - 2 else 'ust'}": round(100 * float(X[(fx >= sinirlar[i]) & (fx < sinirlar[i + 1])].sum()) / top, 1)
            for i in range(len(sinirlar) - 1)}
    return {"sure_s": round(len(x) / sr, 4), "tepe_dbfs": db(tepe), "rms_dbfs": db(rms), "rms100_max_dbfs": db(r100),
            "merkez_hz_en_yuksek_50ms": round(merkez, 1), "tepe_zamani_s": round(int(np.argmax(a)) / sr, 4),
            "zarf20ms_tepe_s": round(zt, 4), "zarf20ms_tepe_orani": round(zt / (len(x) / sr), 3) if len(x) else 0,
            "bas_sessizlik_ms": round(int(ilk[0]) / sr * 1000, 2) if len(ilk) else 0.0,
            "sonum_40db_s": sonum, "bant_enerji_yuzde": bant,
            "dc": float(np.mean(x)), "son_ornek": float(x[-1]) if len(x) else 0.0}


PROJE = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
COLDWAY_ADIM = r"C:\Users\saban\YenıOyun\ColdWay\ColdWay\Assets\Audio\Footsteps - Essentials"
REF_ADLAR = ["isabet_et_1", "uzuv_kopma_1", "kafa_patlama", "bomba_firlat", "isabet_metal_1", "silah_degistir"]
SON_SIRA = ["balta_savur_1", "balta_savur_2", "balta_savur_3", "balta_agir_savur", "balta_et_1", "balta_et_2", "balta_et_3",
            "balta_kemik", "balta_duvar_1", "balta_duvar_2", "balta_cek"]


def _sha(yol):
    import hashlib
    with open(yol, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def _dizi_adim(klipler, sr, adim=0.52, say=20):
    d = np.zeros(int(10 * sr))
    for k in range(say):
        i = int(k * adim * sr)
        c = klipler[k % len(klipler)]
        m = min(len(c), len(d) - i)
        if m > 0: d[i:i + m] += c[:m]
    return d


def saglama(s):
    import glob
    A = os.path.join(PROJE, "Assets")
    sg = os.path.join(KLASOR, "saglama")
    tek = [("Uretilen/bomba_patlama_1.wav", os.path.join(A, "Audio", "Uretilen", "bomba_patlama_1.wav"), ["Explosion", "Boom"]),
           ("Uretilen/isabet_metal_1.wav", os.path.join(A, "Audio", "Uretilen", "isabet_metal_1.wav"), ["Clang", "Ding", "Chink, clink"]),
           ("Weapons/Hand Gun 3.wav (gercek kayit)", os.path.join(A, "Audio", "Weapons", "Hand Gun 3.wav"), ["Gunshot, gunfire", "Bang"]),
           ("Weapons/pompali.mp3 (ffmpeg ile wav)", os.path.join(sg, "pompali.wav"), ["Gunshot, gunfire", "Explosion"]),
           ("Enemy/Scream.mp3 (ffmpeg ile wav)", os.path.join(sg, "Scream.wav"), ["Screaming"]),
           ("Resources/Seslendirme/dalga_1.wav", os.path.join(A, "Resources", "Seslendirme", "dalga_1.wav"), ["Speech"]),
           ("Karantina/gece_bocekleri.wav", os.path.join(A, "Audio", "Karantina", "gece_bocekleri.wav"), ["Cricket", "Insect"]),
           ("Enemy/Steps.mp3 (ffmpeg ile wav, bas agirlikli adim dongusu)", os.path.join(sg, "Steps.wav"), ["Walk, footsteps"])]
    sa = os.path.join(A, "Standard Assets", "Characters", "FirstPersonCharacter", "Audio")
    for i in (1, 2, 3, 4):
        tek.append((f"Standard Assets/Footstep0{i}.wav (tek adim)", os.path.join(sa, f"Footstep0{i}.wav"), ["Walk, footsteps"]))
    oz, adlar, bek = [], [], []
    for ad, yol, b in tek:
        if not os.path.exists(yol): continue
        x, sr, _ = wav_oku(yol)
        oz.append(ozellik(x, sr)); adlar.append(ad); bek.append(b)
    # adim dizileri: tek adim "yurume" degildir; gercek kayitlarla 10 sn yurume dizisi
    ss = [wav_oku(os.path.join(sa, f"Footstep0{i}.wav"))[0] for i in (1, 2, 3, 4)]
    oz.append(ozellik(_dizi_adim(ss, 44100, 0.55, 18), 44100)); adlar.append("Standard Assets Footstep01-04 dizi 10 sn"); bek.append(["Walk, footsteps"])
    for yuzey in ("Gravel", "Wood", "Snow", "Grass", "Tile", "DirtyGround"):
        dos = sorted(glob.glob(os.path.join(COLDWAY_ADIM, f"Footsteps_{yuzey}", f"Footsteps_{yuzey}_Walk", "*.wav")))
        if not dos: continue
        kl = []
        for d in dos:
            x, sr, _ = wav_oku(d)
            kl.append(yeniden_ornekle(x, sr, 44100) if sr != 44100 else x)
        oz.append(ozellik(kl[0], 44100)); adlar.append(f"ColdWay Footsteps_{yuzey}_Walk tek adim"); bek.append(["Walk, footsteps"])
        oz.append(ozellik(_dizi_adim(kl, 44100), 44100)); adlar.append(f"ColdWay Footsteps_{yuzey}_Walk dizi 10 sn"); bek.append(["Walk, footsteps"])
    # pencere karsilastirmasi (HF hanning kullanir; povey ile fark kucuk)
    for ad, yol in (("bomba_patlama_1 povey", tek[0][1]), ("isabet_metal_1 povey", tek[1][1])):
        x, sr, _ = wav_oku(yol)
        oz.append(ozellik(x, sr, "povey")); adlar.append(ad); bek.append(["Explosion", "Boom"] if "bomba" in ad else ["Clang", "Ding"])
    P = s.olasilik(oz)
    out = []
    for ad, b, p in zip(adlar, bek, P):
        sira = min(s.sira(p, e)[0] for e in b)
        out.append({"klip": ad, "beklenen": b, "beklenen_en_iyi_sira": sira, "ilk5": s.ilk(p, 5), "gecti_ilk5": sira <= 5})
    return out


def degerlendir_klip(s, p_tek, p_dizi, tur):
    hedef, ikincil = HEDEF[tur]
    sonuc = {}
    for kip, p in (("tek", p_tek), ("dizi", p_dizi)):
        ilk5 = s.ilk(p, 5)
        hs = min(s.sira(p, e)[0] for e in hedef)
        en = max(hedef, key=lambda e: p[s.etiket.index(e)])
        sonuc[kip] = {"ilk5": ilk5, "hedef_en_iyi_sira": hs, "en_iyi_hedef": [en, round(float(p[s.etiket.index(en)]), 4)],
                      "ilk1_yasak": ilk5[0][0] in YASAK_ILK[tur]}
    t = sonuc["tek"]
    sonuc["gecti"] = (t["hedef_en_iyi_sira"] <= 5) and not t["ilk1_yasak"]
    sonuc["ideal_ilk2"] = t["hedef_en_iyi_sira"] <= 2
    return sonuc


def rapor_yaz():
    s = Siniflayici()
    rapor = {"model": {"repo": "Xenova/ast-finetuned-audioset-10-10-0.4593", "dosya": "onnx/model.onnx (fp32)",
                       "sha256": _sha(os.path.join(MODEL_KLASOR, "model.onnx")),
                       "on_isleme": "numpy: torchaudio sinc_interp_hann ile 16 kHz, Kaldi fbank 128 mel / 25 ms / 10 ms, hanning (HF ASTFeatureExtractor boyle; povey de denendi, fark ihmal edilebilir), on vurgu 0.97, kare basi DC silme, dither yok, log(max(E, eps32)), 1024 kareye sifirla doldur, (x+4.2677393)/(4.5689974*2), cikis sigmoid",
                       "kipler": {"tek": "HF ile birebir: klip tek basina, 10.24 sn'ye fbank sifirla doldurulur (asil olcut)",
                                  "dizi": "ikincil: ayni klip duzensiz araliklarla 10 kez (10 sn), daha 'dagilim ici' kontrol"}}}
    rapor["saglama"] = saglama(s)
    # referanslar
    U = os.path.join(PROJE, "Assets", "Audio", "Uretilen")
    refs = {}
    for ad in REF_ADLAR:
        x, sr, b = wav_oku(os.path.join(U, ad + ".wav"))
        refs[ad] = {"baslik": b, "ist": {k: v for k, v in istatistik(x, sr).items() if k not in ("bant_enerji_yuzde",)}}
    ref_rms = float(np.mean([r["ist"]["rms_dbfs"] for r in refs.values()]))
    ref_r100 = float(np.mean([r["ist"]["rms100_max_dbfs"] for r in refs.values()]))
    rapor["referanslar"] = refs
    rapor["referans_ortalama"] = {"rms_dbfs": round(ref_rms, 2), "rms100_max_dbfs": round(ref_r100, 2)}
    # son klipler
    son = os.path.join(KLASOR, "son")
    oz, kl = [], []
    for ad in SON_SIRA:
        yol = os.path.join(son, ad + ".wav")
        x, sr, b = wav_oku(yol)
        oz += [ozellik(x, sr), ozellik(dizi_yap(x, sr), sr)]
        kl.append((ad, yol, x, sr, b))
    P = s.olasilik(oz)
    klipler, ozet = {}, []
    for k, (ad, yol, x, sr, b) in enumerate(kl):
        tur = tur_bul(ad)
        st = istatistik(x, sr)
        d = degerlendir_klip(s, P[2 * k], P[2 * k + 1], tur)
        pcm = np.frombuffer(open(yol, "rb").read()[44:], "<i2")
        klipler[ad] = {"yol": yol, "sha256": _sha(yol), "tur": tur, "baslik": b, "ist": st,
                       "kirpma_yok": bool(np.max(np.abs(pcm.astype(np.int32))) < 32767), "dc_ornek": float(np.mean(pcm)),
                       "rms_fark_referans_db": round(st["rms_dbfs"] - ref_rms, 2), "rms100_fark_referans_db": round(st["rms100_max_dbfs"] - ref_r100, 2),
                       "hedef_etiketler": HEDEF[tur][0], "siniflandirma": d}
        ozet.append({"klip": ad, "gecti": d["gecti"], "tek_ilk1": d["tek"]["ilk5"][0], "hedef_sira": d["tek"]["hedef_en_iyi_sira"],
                     "en_iyi_hedef": d["tek"]["en_iyi_hedef"], "dizi_hedef_sira": d["dizi"]["hedef_en_iyi_sira"]})
    rapor["klipler"] = klipler
    rapor["ozet"] = ozet
    with open(os.path.join(KLASOR, "rapor.json"), "w", encoding="utf-8") as f:
        json.dump(rapor, f, ensure_ascii=False, indent=1)
    for o in ozet:
        print(json.dumps(o, ensure_ascii=False))
    for g in rapor["saglama"]:
        print("SAGLAMA", json.dumps(g, ensure_ascii=False))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if "--rapor" in sys.argv:
        rapor_yaz()
        sys.exit(0)
    arg = sys.argv[1:]
    k, pencere, dosyalar = 5, "hanning", []
    i = 0
    while i < len(arg):
        if arg[i] == "--top": k = int(arg[i + 1]); i += 2
        elif arg[i] == "--pencere": pencere = arg[i + 1]; i += 2
        else: dosyalar.append(arg[i]); i += 1
    s = Siniflayici()
    oz, bilgi = [], []
    for d in dosyalar:
        x, sr, b = wav_oku(d)
        oz.append(ozellik(x, sr, pencere))
        bilgi.append((d, b, istatistik(x, sr)))
    P = s.olasilik(oz)
    for (d, b, st), p in zip(bilgi, P):
        print(json.dumps({"dosya": os.path.basename(d), "baslik": b, "ilk": s.ilk(p, k), "ist": st}, ensure_ascii=False))
