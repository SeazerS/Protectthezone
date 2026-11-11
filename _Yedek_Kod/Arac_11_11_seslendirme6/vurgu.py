# vurgu olcusu (6. tur): duz / robotik okuma ile vurgulu insan okumasini ayirmak icin. ses calmaz.
# - tepe_std_db: hece tepelerinin dB farki (vurgulu kelime digerlerinden belirgin yuksek mi)
# - tepe_fark_db: en guclu hece ile tepelerin medyani arasi (bir kelimeye yuklenme)
# - atak_ms: konusma basinda enerjinin -20 dB'den tepeye cikisi (spiker icin keskin giris)
# - f0_tepe_st: perde tepesinin medyana gore yuksekligi (vurgulu hecede perde sicrama)
# - son_dusus_st: son 300 ms perde dususu (emir cumlesi duser / soru yukselir)
import numpy as np
import librosa

HOP = 160


def olc(x, sr):
    y = librosa.resample(np.asarray(x, dtype=np.float32), orig_sr=sr, target_sr=16000) if sr != 16000 else np.asarray(x, dtype=np.float32)
    rms = librosa.feature.rms(y=y, frame_length=640, hop_length=HOP)[0]
    db = 20 * np.log10(rms + 1e-9)
    ust = db.max()
    konusma = np.nonzero(db > ust - 30)[0]
    out = dict(tepe_std_db=0.0, tepe_fark_db=0.0, atak_ms=999.0, f0_tepe_st=0.0, son_dusus_st=0.0, hece=0)
    if len(konusma) < 10: return out
    a, b = konusma[0], konusma[-1]
    zarf = np.convolve(rms, np.ones(6) / 6, mode="same")
    zn = zarf / (zarf.max() + 1e-9)
    tepe = librosa.util.peak_pick(zn, pre_max=5, post_max=5, pre_avg=6, post_avg=6, delta=0.04, wait=7)
    tepe = tepe[(tepe >= a) & (tepe <= b) & (db[tepe] > ust - 25)]
    out["hece"] = int(len(tepe))
    if len(tepe) >= 2:
        td = db[tepe]
        out["tepe_std_db"] = round(float(np.std(td)), 2)
        out["tepe_fark_db"] = round(float(td.max() - np.median(td)), 2)
    # atak: ilk -20 dB gecisinden ilk tepeye
    ilk = np.nonzero(db > ust - 20)[0]
    if len(ilk):
        i0 = ilk[0]
        j = i0 + int(np.argmax(db[i0:i0 + 30])) if i0 + 1 < len(db) else i0
        out["atak_ms"] = round((j - i0) * HOP / 16.0, 1)
    f0, vf, _ = librosa.pyin(y, fmin=60, fmax=420, sr=16000, frame_length=1024, hop_length=HOP, fill_na=np.nan)
    ses = np.isfinite(f0) & vf.astype(bool)
    if ses.sum() >= 8:
        f = f0[ses]
        st = 12 * np.log2(f / np.median(f))
        out["f0_tepe_st"] = round(float(np.percentile(st, 97)), 2)
        idx = np.nonzero(ses)[0]
        son = idx[idx >= b - int(0.3 * 16000 / HOP)]
        ilk_ = idx[(idx >= a) & (idx < b - int(0.3 * 16000 / HOP))]
        if len(son) >= 3 and len(ilk_) >= 3:
            out["son_dusus_st"] = round(float(np.median(12 * np.log2(f0[ilk_] / np.median(f))) - np.median(12 * np.log2(f0[son] / np.median(f)))), 2)
    return out


def puan(v, d, karakter):
    """vurgu + drama birlesik puan; d = drama.olc ciktisi"""
    p = 0.9 * v["tepe_std_db"] + 0.5 * v["tepe_fark_db"] + 0.35 * v["f0_tepe_st"] + 0.25 * d["f0_aralik_st"] + 0.8 * d["yon_degisim_sn"]
    hiz = d.get("hiz") or 12
    if karakter == "spiker":
        # keskin giris, kisa ve tek soluk
        p += 2.0 if v["atak_ms"] <= 60 else (1.0 if v["atak_ms"] <= 110 else 0.0)
        if d["konusma_sure"] > 1.9: p -= 3.0 * (d["konusma_sure"] - 1.9)
        if hiz < 8: p -= 0.8 * (8 - hiz)
        # tok tini kalsin: bagirirken cok tize kacan okuma (perde kaydirma YOK, sadece secimde)
        if d["f0_med"] > 170: p -= 0.08 * (d["f0_med"] - 170)
    else:
        if hiz < 10: p -= 0.5 * (10 - hiz)
        if hiz > 18: p -= 0.4 * (hiz - 18)
        p += 0.3 * max(0.0, v["son_dusus_st"])
    return round(p, 3)
