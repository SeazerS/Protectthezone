# oyundaki WAV klipleri olcer: sure, kanal, ornekleme, tepe (dBFS), RMS (dBFS), bastaki sessizlik, kirpilma, DC kaymasi.
# python ses_olc.py <Assets/Audio klasoru> [cikti.csv]     (mp3 / ogg atlanir, sayilir)
import sys, os, struct, csv
import numpy as np

def wav_oku(yol):
    with open(yol, 'rb') as f:
        veri = f.read()
    if veri[:4] != b'RIFF' or veri[8:12] != b'WAVE':
        return None
    i = 12; fmt = None; data = None
    while i + 8 <= len(veri):
        ad = veri[i:i+4]; n = struct.unpack('<I', veri[i+4:i+8])[0]
        govde = veri[i+8:i+8+n]
        if ad == b'fmt ':
            fmt = struct.unpack('<HHIIHH', govde[:16])
            if fmt[0] == 0xFFFE and n >= 26:   # EXTENSIBLE: gercek bicim alt tipte
                fmt = (struct.unpack('<H', govde[24:26])[0],) + fmt[1:]
        elif ad == b'data':
            data = govde
        i += 8 + n + (n & 1)
    if fmt is None or data is None:
        return None
    bicim, kanal, sr, _, _, bit = fmt
    if bicim == 1 and bit == 16: x = np.frombuffer(data, '<i2').astype(np.float64) / 32768.0
    elif bicim == 1 and bit == 24:
        b = np.frombuffer(data[:len(data) // 3 * 3], np.uint8).reshape(-1, 3).astype(np.int32)
        v = b[:, 0] | (b[:, 1] << 8) | (b[:, 2] << 16); v = np.where(v >= 1 << 23, v - (1 << 24), v); x = v / 8388608.0
    elif bicim == 1 and bit == 32: x = np.frombuffer(data, '<i4').astype(np.float64) / 2147483648.0
    elif bicim == 1 and bit == 8: x = (np.frombuffer(data, np.uint8).astype(np.float64) - 128.0) / 128.0
    elif bicim == 3 and bit == 32: x = np.frombuffer(data, '<f4').astype(np.float64)
    else: return None
    x = x[:len(x) // kanal * kanal].reshape(-1, kanal)
    return x, sr, kanal, bit

def db(v): return 20 * np.log10(max(v, 1e-9))

def main():
    kok = sys.argv[1]; cikti = sys.argv[2] if len(sys.argv) > 2 else None
    satirlar = []; atlanan = 0
    for d, _, dosyalar in os.walk(kok):
        for ad in sorted(dosyalar):
            yol = os.path.join(d, ad)
            if ad.lower().endswith(('.mp3', '.ogg')): atlanan += 1; continue
            if not ad.lower().endswith('.wav'): continue
            r = wav_oku(yol)
            if r is None: satirlar.append([os.path.relpath(yol, kok), 'OKUNAMADI'] + [''] * 8); continue
            x, sr, kanal, bit = r
            mono = x.mean(axis=1)
            sure = len(mono) / sr
            tepe = np.abs(x).max()
            rms = np.sqrt((mono ** 2).mean())
            # bastaki sessizlik: -50 dBFS'i asan ilk ornek
            esik = 10 ** (-50 / 20); ilk = np.argmax(np.abs(mono) > esik) if (np.abs(mono) > esik).any() else len(mono)
            kirpilan = int((np.abs(x) >= 0.999).sum())
            dc = abs(mono.mean())
            satirlar.append([os.path.relpath(yol, kok), f'{sure:.2f}', kanal, sr, bit, f'{db(tepe):.1f}', f'{db(rms):.1f}', f'{ilk / sr * 1000:.0f}', kirpilan, f'{dc:.4f}'])
    if cikti:
        with open(cikti, 'w', newline='', encoding='utf-8') as f:
            w = csv.writer(f); w.writerow(['dosya', 'sure_sn', 'kanal', 'ornekleme', 'bit', 'tepe_dBFS', 'rms_dBFS', 'bas_sessizlik_ms', 'kirpilan', 'dc']); w.writerows(satirlar)
    print(f'{len(satirlar)} wav olculdu, {atlanan} mp3/ogg atlandi')
    return satirlar

if __name__ == '__main__':
    main()
