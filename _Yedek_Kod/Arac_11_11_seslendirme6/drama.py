# drama olcusu (duz okuma mu, inisli cikisli mi): pyin perde -> yarim ton; std, p90-p10 araligi, saniyede |degisim|,
# saniyede yon degisimi (>=2 yt cikinti), 50 ms enerji araligi (p95-p10 dB), konusma hizi (harf/sn). ses calmaz.
# modul: olc(x, sr, harf=None) -> dict      cli: python drama.py <etiket> <kalip ...> [--json <cikti.json>]
import glob, json, os, re, struct, sys
import numpy as np
import librosa
from scipy.signal import find_peaks, medfilt

HOP = 160  # 10 ms @ 16 kHz


def oku(yol):
    b = open(yol, "rb").read()
    i, fmt, sr, ch, bit, veri = 12, None, None, None, None, None
    while i + 8 <= len(b):
        ad, boy = b[i:i + 4], struct.unpack("<I", b[i + 4:i + 8])[0]
        if ad == b"fmt ": fmt, ch, sr = struct.unpack("<HHI", b[i + 8:i + 16]); bit = struct.unpack("<H", b[i + 22:i + 24])[0]
        elif ad == b"data": veri = b[i + 8:i + 8 + boy]
        i += 8 + boy + (boy & 1)
    x = np.frombuffer(veri, dtype="<f4").astype(np.float64) if fmt == 3 else np.frombuffer(veri, dtype="<i2").astype(np.float64) / 32768.0
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


SIRA = {"1": "birinci", "2": "ikinci", "3": "üçüncü", "4": "dördüncü", "5": "beşinci"}


def harf_sayisi(metin):
    s = re.sub(r"\b([1-5])\.", lambda m: SIRA[m.group(1)], metin).replace("İ", "i").replace("I", "ı").lower()
    return len("".join(c for c in s if c.isalnum()))


def olc(x, sr, harf=None):
    y = librosa.resample(np.asarray(x, dtype=np.float32), orig_sr=sr, target_sr=16000) if sr != 16000 else np.asarray(x, dtype=np.float32)
    f0, vf, _ = librosa.pyin(y, fmin=60, fmax=400, sr=16000, frame_length=1024, hop_length=HOP, fill_na=np.nan)
    rms = librosa.feature.rms(y=y, frame_length=800, hop_length=HOP)[0]
    db = 20 * np.log10(rms + 1e-9)
    konusma = db > db.max() - 35
    k = np.nonzero(db > db.max() - 30)[0]
    konusma_sure = (k[-1] - k[0] + 1) * HOP / 16000 if len(k) else len(y) / 16000
    out = dict(sure=round(len(y) / 16000, 2), konusma_sure=round(konusma_sure, 2),
               enerji_aralik_db=round(float(np.percentile(db[konusma], 95) - np.percentile(db[konusma], 10)), 1) if konusma.sum() > 3 else 0.0,
               hiz=round(harf / konusma_sure, 1) if harf else None)
    sesli = np.isfinite(f0) & (vf.astype(bool))
    if sesli.sum() < 8:
        out.update(f0_med=0, f0_std_st=0.0, f0_aralik_st=0.0, degisim_st_sn=0.0, yon_degisim=0, yon_degisim_sn=0.0, sesli_oran=round(float(sesli.mean()), 2))
        return out
    idx = np.nonzero(sesli)[0]
    f = f0[idx]
    med = float(np.median(f))
    st = 12 * np.log2(f / med)
    sm = medfilt(st, 5) if len(st) >= 5 else st
    tepe, _ = find_peaks(sm, prominence=2.0)
    cukur, _ = find_peaks(-sm, prominence=2.0)
    ardisik = np.diff(idx) == 1
    d = np.abs(np.diff(st))[ardisik]
    out.update(f0_med=round(med), f0_std_st=round(float(np.std(st)), 2), f0_aralik_st=round(float(np.percentile(st, 90) - np.percentile(st, 10)), 2),
               degisim_st_sn=round(float(d.sum() / max(0.1, len(idx) * HOP / 16000)), 1), yon_degisim=int(len(tepe) + len(cukur)),
               yon_degisim_sn=round((len(tepe) + len(cukur)) / konusma_sure, 2), sesli_oran=round(float(sesli.mean()), 2))
    return out


def puan(m):
    # drama puani: aralik + yon degisimi + std + enerji; secimde kullanilir (kalibrasyon: tur2 ~ 3.5, insan dramatik > 6)
    return round(0.30 * m["f0_aralik_st"] + 1.2 * m["yon_degisim_sn"] + 0.5 * m["f0_std_st"] + 0.06 * m["enerji_aralik_db"], 2)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    arg = sys.argv[1:]
    js = None
    if "--json" in arg:
        i = arg.index("--json"); js = arg[i + 1]; del arg[i:i + 2]
    etiket, kaliplar = arg[0], arg[1:]
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import satirlar5 as S
    metin = {s["ad"]: s["metin"] for s in S.SATIRLAR}
    R = {}
    for k in kaliplar:
        for d in sorted(glob.glob(k)):
            ad = os.path.basename(d)[:-4]
            kok = ad.split("__")[0]
            x, sr = oku(d)
            m = olc(x, sr, harf_sayisi(metin[kok]) if kok in metin else None)
            m["puan"] = puan(m)
            R[d] = m
            print(f"{ad:24s} {m['sure']:5.2f}s f0 {m['f0_med']:4d} std {m['f0_std_st']:4.1f} aralik {m['f0_aralik_st']:4.1f} yon/sn {m['yon_degisim_sn']:4.2f} degisim {m['degisim_st_sn']:5.1f} enerji {m['enerji_aralik_db']:4.1f} hiz {m['hiz']} puan {m['puan']}", flush=True)
    if R:
        a = lambda k: np.mean([v[k] for v in R.values() if v[k] is not None])
        print(f"== {etiket:28s} n={len(R):3d} f0std {a('f0_std_st'):.2f} aralik {a('f0_aralik_st'):.2f} yon/sn {a('yon_degisim_sn'):.2f} degisim {a('degisim_st_sn'):.1f} enerji {a('enerji_aralik_db'):.1f} hiz {a('hiz'):.1f} puan {a('puan'):.2f}")
    if js: json.dump(R, open(js, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
