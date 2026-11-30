# Doku ve ses ithal ayarlari: sikistirmasiz doku, okunur doku, mipmapsiz 3B doku, buyuk ses kliplerinin yukleme turu
import os, re, sys, wave, collections
kok = sys.argv[1]
A = os.path.join(kok, "Assets")
doku_uz = (".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff", ".exr", ".hdr", ".bmp")
ses_uz = (".wav", ".mp3", ".ogg", ".aif", ".aiff")
sorun = collections.defaultdict(list)
ses_satir = []
for d, _, fs in os.walk(A):
    for f in fs:
        p = os.path.join(d, f)
        lo = f.lower()
        if lo.endswith(doku_uz) and os.path.exists(p + ".meta"):
            m = open(p + ".meta", encoding="utf-8", errors="ignore").read()
            boyut = os.path.getsize(p)
            tur = re.search(r"textureType: (-?\d+)", m)
            tur = int(tur.group(1)) if tur else -9
            okunur = re.search(r"isReadable: (\d)", m)
            mip = re.search(r"enableMipMap: (\d)", m)
            # Standalone platform ayari varsa onu, yoksa DefaultTexturePlatform
            plat = re.findall(r"- serializedVersion: \d+\s*\n\s*buildTarget: (\w+)\s*\n\s*maxTextureSize: (\d+)\s*\n\s*resizeAlgorithm: \d+\s*\n\s*textureFormat: (-?\d+)\s*\n\s*textureCompression: (\d)\s*\n\s*compressionQuality: \d+\s*\n\s*crunchedCompression: \d\s*\n\s*allowsAlphaSplitting: \d\s*\n\s*overridden: (\d)", m)
            vars_ = {p_[0]: p_ for p_ in plat}
            d0 = vars_.get("DefaultTexturePlatform")
            st = vars_.get("Standalone")
            etkin = st if (st and st[4] == "1") else d0
            rel = os.path.relpath(p, kok)
            if etkin and etkin[3] == "0" and etkin[2] in ("-1", "4", "5", "3"):
                sorun["sikistirmasiz"].append((boyut, rel, tur))
            if okunur and okunur.group(1) == "1":
                sorun["okunur"].append((boyut, rel, tur))
            if mip and mip.group(1) == "0" and tur in (0, 1):
                sorun["mipmapsiz_3b"].append((boyut, rel, tur))
        elif lo.endswith(ses_uz) and os.path.exists(p + ".meta"):
            m = open(p + ".meta", encoding="utf-8", errors="ignore").read()
            lt = re.search(r"loadType: (\d)", m)
            cf = re.search(r"compressionFormat: (\d)", m)
            pre = re.search(r"preloadAudioData: (\d)", m)
            bg = re.search(r"loadInBackground: (\d)", m)
            sure = -1.0
            if lo.endswith(".wav"):
                try:
                    with wave.open(p) as w:
                        sure = w.getnframes() / float(w.getframerate())
                except Exception:
                    pass
            ses_satir.append((os.path.getsize(p), sure, lt.group(1) if lt else "?", cf.group(1) if cf else "?", pre.group(1) if pre else "?", bg.group(1) if bg else "?", os.path.relpath(p, kok)))
for k, v in sorun.items():
    v.sort(reverse=True)
    print("==", k, len(v), "dosya", sum(x[0] for x in v) // 1024 // 1024, "MB kaynak")
    for x in v[:12]:
        print("   ", x[0] // 1024, "KB tur", x[2], x[1])
print("== ses: loadType 0=DecompressOnLoad 1=CompressedInMemory 2=Streaming; format 0=PCM 1=Vorbis 2=ADPCM")
ses_satir.sort(reverse=True)
say = collections.Counter((s[2], s[3]) for s in ses_satir)
print("   toplam", len(ses_satir), dict(say))
for s in ses_satir[:25]:
    print("   %6d KB %6.1f sn load=%s fmt=%s preload=%s bg=%s %s" % (s[0] // 1024, s[1], s[2], s[3], s[4], s[5], s[6]))
