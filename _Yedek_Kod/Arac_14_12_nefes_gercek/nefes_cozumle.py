# 14.12 gercek nefes kayitlarini (CC0, E:\ptz_indir_nefes) tek tek nefeslere boler: zarf, olaylar, sure, tepe, parlaklik; her dosyaya ozet gorsel.
# kullanim: python -I nefes_cozumle.py <kaynak klasor> <rapor klasor>
import os, sys, struct, json
import numpy as np

SR = 44100


def wav_oku(yol):
    b = open(yol, "rb").read()
    assert b[:4] == b"RIFF" and b[8:12] == b"WAVE", yol
    i, fmt, veri = 12, None, None
    while i + 8 <= len(b):
        ad, boy = b[i:i + 4], struct.unpack("<I", b[i + 4:i + 8])[0]
        govde = b[i + 8:i + 8 + boy]
        if ad == b"fmt ":
            tag, kanal, sr, _, _, bit = struct.unpack("<HHIIHH", govde[:16])
            if tag == 0xFFFE:
                tag = struct.unpack("<H", govde[24:26])[0]
            fmt = (tag, kanal, sr, bit)
        elif ad == b"data":
            veri = govde
        i += 8 + boy + (boy & 1)
    tag, kanal, sr, bit = fmt
    if tag == 3 and bit == 32:
        x = np.frombuffer(veri[:len(veri) // 4 * 4], "<f4").astype(np.float64)
    elif tag == 1 and bit == 16:
        x = np.frombuffer(veri[:len(veri) // 2 * 2], "<i2").astype(np.float64) / 32768
    elif tag == 1 and bit == 24:
        a = np.frombuffer(veri[:len(veri) // 3 * 3], np.uint8).reshape(-1, 3)
        v = (a[:, 0].astype(np.int32) | (a[:, 1].astype(np.int32) << 8) | (a[:, 2].astype(np.int32) << 16))
        v = np.where(v >= 1 << 23, v - (1 << 24), v)
        x = v.astype(np.float64) / (1 << 23)
    else:
        raise ValueError("bicim %s" % (fmt,))
    x = x[: len(x) // kanal * kanal].reshape(-1, kanal).mean(axis=1)
    if sr != SR:
        t = np.arange(int(len(x) * SR / sr)) / SR
        x = np.interp(t, np.arange(len(x)) / sr, x)
    return x


def zarf(x, pen=0.02, adim=0.005):
    w, h = int(pen * SR), int(adim * SR)
    n = max(1, (len(x) - w) // h)
    e = np.array([np.sqrt(np.mean(x[i * h:i * h + w] ** 2)) for i in range(n)])
    return 20 * np.log10(e + 1e-9), h / SR


def parlaklik(x):
    if len(x) < 1024:
        return 0.0
    X = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    f = np.fft.rfftfreq(len(x), 1 / SR)
    return float((X * f).sum() / (X.sum() + 1e-12))


def olaylar(x):
    db, ad = zarf(x)
    taban = np.percentile(db, 10)
    tepe = db.max()
    esik = max(taban + 8, tepe - 32)
    ust = db > esik
    sonuc, i = [], 0
    while i < len(ust):
        if ust[i]:
            j = i
            while j < len(ust) and ust[j]:
                j += 1
            sonuc.append((i, j))
            i = j
        else:
            i += 1
    # 60 ms'den kisa bosluklari birlestir
    bir = []
    for a, b in sonuc:
        if bir and (a - bir[-1][1]) * ad < 0.06:
            bir[-1] = (bir[-1][0], b)
        else:
            bir.append((a, b))
    out = []
    for a, b in bir:
        t0, t1 = a * ad, b * ad + 0.02
        if t1 - t0 < 0.12:
            continue
        s = x[int(t0 * SR):int(t1 * SR)]
        out.append(dict(t0=round(t0, 3), t1=round(t1, 3), sure=round(t1 - t0, 3), tepe_db=round(float(db[a:b].max()), 1),
                        ort_db=round(float(db[a:b].mean()), 1), parlak=round(parlaklik(s)), taban_db=round(float(taban), 1)))
    return out, db, ad


def gorsel(x, db, ad, olay, yol):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    fig, ax = plt.subplots(2, 1, figsize=(14, 4.5), sharex=True)
    t = np.arange(len(db)) * ad
    ax[0].plot(t, db, lw=0.6)
    for i, o in enumerate(olay):
        ax[0].axvspan(o["t0"], o["t1"], color="orange", alpha=0.25)
        ax[0].text(o["t0"], db.max(), str(i), fontsize=7)
    n = 1024
    h = 256
    k = (len(x) - n) // h
    S = np.array([np.abs(np.fft.rfft(x[i * h:i * h + n] * np.hanning(n))) for i in range(0, k, 2)]).T
    ax[1].imshow(20 * np.log10(S[:200] + 1e-9), aspect="auto", origin="lower", extent=[0, len(x) / SR, 0, 200 * SR / n], cmap="magma", vmin=-80)
    fig.tight_layout()
    fig.savefig(yol, dpi=70)
    plt.close(fig)


def main():
    kaynak, rapor = sys.argv[1], sys.argv[2]
    os.makedirs(rapor, exist_ok=True)
    tum = {}
    for kok, _, dosyalar in os.walk(kaynak):
        for d in sorted(dosyalar):
            if not d.lower().endswith(".wav"):
                continue
            if not any(k in d.lower() for k in ("breath", "gasp", "tired", "freaked")):
                continue
            yol = os.path.join(kok, d)
            x = wav_oku(yol)
            o, db, ad = olaylar(x)
            ad_ = os.path.relpath(yol, kaynak)
            tum[ad_] = dict(sure=round(len(x) / SR, 2), olay=o)
            gorsel(x, db, ad, o, os.path.join(rapor, ad_.replace(os.sep, "_") + ".png"))
            print("== %s %.1f sn, %d olay" % (ad_, len(x) / SR, len(o)))
            for i, e in enumerate(o):
                print("  %2d %6.2f-%6.2f %.2f sn tepe %5.1f ort %5.1f parlak %5d" % (i, e["t0"], e["t1"], e["sure"], e["tepe_db"], e["ort_db"], e["parlak"]))
    json.dump(tum, open(os.path.join(rapor, "olaylar.json"), "w"), indent=1)


if __name__ == "__main__":
    main()
