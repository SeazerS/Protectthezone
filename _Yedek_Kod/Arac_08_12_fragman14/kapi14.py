# -*- coding: utf-8 -*-
# 09.12 fragman 14 kapilari (Fable): sure 86-90 sn, 1080p30, ses -12.5 +-0.5 LUFS ve <= -1 dBTP (iki gecisli loudnorm, video kopyalanir),
# boss oncesi sessizlik (son 0.30 sn rms <= -45 dBFS, sonlanmis dosyada), boss sozu kesiti whisper icin wav.
# python kapi14.py <aday.mp4> <son.mp4>
import json, os, re, subprocess, sys, wave
import numpy as np
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"
FP = r"E:\ptz_tts\ffmpeg\ffprobe.exe"
OUT = r"E:\ptz_out\fragman14"
aday, son = sys.argv[1], sys.argv[2]
# 09.12: ucuncu arguman verilirse goruntu o (onayli) dosyadan kopyalanir, ses adaydan gelir (goruntu yeniden kodlanmaz)
goruntu = sys.argv[3] if len(sys.argv) > 3 else None
sonuc = []


def kontrol(ok, metin):
    sonuc.append(("TAMAM " if ok else "HATA  ") + metin)
    print(sonuc[-1])


def calis(args):
    return subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")


# 1) loudnorm iki gecis (dogrusal), video kopya. 09.12: once yalniz tepeleri kirpan sinirlayici (limit 0.77, atak 1 ms, birakma 60 ms;
#    I'yi ~0.2 dB dusurur), boylece -12.5'e dogrusal kip kalir (13'te / 14 ilk teslimde dinamik AGC'ye dusuyordu, LRA 4.9 -> 4.2)
SINIR = "alimiter=limit=0.77:attack=1:release=60:level=false"   # 09.12: 0.79 AAC sonrasi -1.0 dBTP (sinirda) verdi
r = calis([FF, "-hide_banner", "-i", aday, "-af", SINIR + ",loudnorm=I=-12.5:TP=-1.5:LRA=11:print_format=json", "-f", "null", "-"])
js = json.loads(r.stderr[r.stderr.rfind("{"):r.stderr.rfind("}") + 1])
print("olcum 1 (sinirlayici sonrasi):", js["input_i"], "LUFS", js["input_tp"], "dBTP", "LRA", js["input_lra"])
af = SINIR + (",loudnorm=I=-12.5:TP=-1.5:LRA=11:measured_I={input_i}:measured_TP={input_tp}:measured_LRA={input_lra}:measured_thresh={input_thresh}"
              ":offset={target_offset}:linear=true:print_format=json").format(**js)
# sinirlayici oncesi LRA (ek kapi: en cok 0.3 LU dussun)
r0 = calis([FF, "-hide_banner", "-i", aday, "-af", "ebur128", "-f", "null", "-"])
LRA0 = float(re.search(r"LRA:\s+(-?[\d.]+) LU", r0.stderr[r0.stderr.rfind("Summary:"):]).group(1))
if goruntu:
    r = calis([FF, "-hide_banner", "-y", "-i", goruntu, "-i", aday, "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy", "-af", af, "-ar", "48000",
               "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", son])
else:
    r = calis([FF, "-hide_banner", "-y", "-i", aday, "-c:v", "copy", "-af", af, "-ar", "48000", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", son])
js2 = json.loads(r.stderr[r.stderr.rfind("{"):r.stderr.rfind("}") + 1])
kontrol(js2.get("normalization_type") == "linear", "loudnorm kipi %s (dogrusal olmali)" % js2.get("normalization_type"))
# 2) son dosyanin olcumu
r = calis([FF, "-hide_banner", "-i", son, "-af", "ebur128=peak=true", "-f", "null", "-"])
oz = r.stderr[r.stderr.rfind("Summary:"):]
I = float(re.search(r"I:\s+(-?[\d.]+) LUFS", oz).group(1)); TP = float(re.search(r"Peak:\s+(-?[\d.]+) dBFS", oz).group(1))
LRA = float(re.search(r"LRA:\s+(-?[\d.]+) LU", oz).group(1))
kontrol(abs(I + 12.5) <= 0.5, "ses yuksekligi %.1f LUFS (-12.5 +- 0.5), LRA %.1f" % (I, LRA))
kontrol(LRA0 - LRA <= 0.3, "LRA sinirlayici oncesi %.1f -> son %.1f (en cok 0.3 LU dusus)" % (LRA0, LRA))
kontrol(TP <= -1.0, "gercek tepe %.1f dBTP (<= -1)" % TP)
# ffprobe yok: ffmpeg -i bilgisi
bil = calis([FF, "-hide_banner", "-i", son]).stderr
hh, mm, ss = re.search(r"Duration: (\d+):(\d+):([\d.]+)", bil).groups()
sure = int(hh) * 3600 + int(mm) * 60 + float(ss)
vs = re.search(r"Video: .*?, (\d+)x(\d+).*?, ([\d.]+) fps", bil)
kontrol(86.0 <= sure <= 90.0, "sure %.2f sn (86-90)" % sure)
kontrol(vs is not None and vs.group(1) == "1920" and vs.group(2) == "1080" and float(vs.group(3)) == 30.0,
        "goruntu %s" % (vs.group(0)[:60] if vs else "?"))
# 3) boss oncesi sessizlik (son dosyadan)
et = {}
for l in open(os.path.join(OUT, "etiket14.txt")):
    a = l.split()
    if len(a) == 3: et[a[0]] = (float(a[1]), float(a[2]))
wv = os.path.join(OUT, "kapi14_ses.wav")
calis([FF, "-hide_banner", "-y", "-i", son, "-vn", "-ac", "2", "-ar", "48000", "-c:a", "pcm_s16le", wv])
w = wave.open(wv, "rb"); sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32).reshape(-1, 2) / 32768.0; w.close()
tbv = et["boss_vurus"][0]
s0 = x[int((tbv - 0.30) * sr):int(tbv * sr)]
rms = 20 * np.log10(np.sqrt(np.mean(s0 ** 2)) + 1e-12)
kontrol(rms <= -45.0, "boss oncesi son 0.30 sn rms %.1f dBFS (<= -45)" % rms)
on = x[int((tbv - 0.40) * sr):int((tbv - 0.30) * sr)]
print("BILGI sessizlik ilk 0.10 sn rms %.1f dBFS (sonum)" % (20 * np.log10(np.sqrt(np.mean(on ** 2)) + 1e-12)))
# darbe kesimde: kesimden sonraki ilk 2 karede tepe, onceki 0.3 sn'nin 30 dB ustunde
d0 = x[int(tbv * sr):int((tbv + 2 / 30) * sr)]
kontrol(20 * np.log10(np.abs(d0).max() + 1e-12) - rms > 30, "darbe kesimin ilk 2 karesinde (tepe %.1f dBFS)" % (20 * np.log10(np.abs(d0).max() + 1e-12)))
# 3b) 09.12 (Fable): en yuksek 0.4 sn pencere bir atis / patlama / boss darbesi; inceleme kesitleri en yuksek atistan en az 5 dB asagida
mo = x.mean(axis=1); nw = int(0.4 * sr); kk = len(mo) // nw
pr = 20 * np.log10(np.sqrt((mo[:kk * nw].reshape(kk, nw) ** 2).mean(axis=1)) + 1e-9)
def kesit_max(ad):
    t0, s = et[ad]; a = int(t0 / 0.4); b = max(a + 1, int((t0 + s) / 0.4))
    return float(pr[a:b].max())
ATIS = ("keles", "keles_sekme", "pompali", "magnum", "sniper", "balta", "varil", "bomba_hava", "seri", "bombaci_sersem", "dev_simsek",
        "boss_vurus", "boss_kukreme", "y_boss", "suru_yavas", "kil_yakin", "fener_yuz")
enb = int(np.argmax(pr)); tt = enb * 0.4
en_ad = next((ad for ad, (t0, s) in et.items() if t0 <= tt < t0 + s), "?")
# Fable (15:55 duzeltmesi): pencerenin baskin kaynagi sayilir; atis kesitinin bitiminden sonraki 2 sn gumleme kuyrugu o atisa aittir
kaynak = en_ad if en_ad in ATIS else next((ad for ad in ATIS if ad in et and et[ad][0] + et[ad][1] <= tt + 0.4 <= et[ad][0] + et[ad][1] + 2.0), None)
kontrol(kaynak is not None, "en yuksek 0.4 sn pencere %.1f sn '%s' (%.1f dB), baskin kaynak: %s" % (tt, en_ad, pr[enb], kaynak or "atis degil"))
# inceleme sesleri tek basina (OLAY_OLC olcumu, Fable kurali A <= B - 5 ve A <= C + 1): olay_olc.log'dan
oo = os.path.join(OUT, "olay_olc.log")
if os.path.exists(oo):
    sat = [l.split() for l in open(oo, encoding="utf-8", errors="replace") if l.startswith("OLAY ")]
    db = lambda l: float(l[-2])
    A = max(db(l) for l in sat if l[1] in ("magnum_cevir", "sniper_ayar"))
    B = max(db(l) for l in sat if l[2] == "ates" or l[3] in ("pompali", "MagnumSes", "Taramalises") or l[3].startswith("bomba_patlama"))
    C = max(db(l) for l in sat if l[1] not in ("magnum_cevir", "sniper_ayar") and re.match(r"(surgu\w*|magnum_horoz|Sarjordoldurma|silah_degistir|kurma\w*|bomba_pim|horoz\w*)$", l[3]))
    kontrol(A <= B - 5 and A <= C + 1, "inceleme tek basina A %.1f dB, en yuksek atis B %.1f, 13 mekanik en yuksek C %.1f (A <= B-5 ve A <= C+1)" % (A, B, C))
# 4) boss sozu kesitleri (whisper): soz kesiti basindan kukremeye, bir de 0.3 sn once baslayan
os.makedirs(os.path.join(OUT, "whisper14"), exist_ok=True)
for ad, ofs in (("soz_kesit", 0.0), ("soz_once03", -0.3)):
    a0 = et["boss_soz"][0] + ofs; a1 = et["boss_kukreme"][0]
    calis([FF, "-hide_banner", "-y", "-ss", "%.3f" % a0, "-to", "%.3f" % a1, "-i", son, "-vn", "-ac", "1", "-ar", "16000", os.path.join(OUT, "whisper14", ad + ".wav")])
open(os.path.join(OUT, "kapi14.txt"), "w", encoding="utf-8").write("\n".join(sonuc) + "\n")
print("hata", sum(1 for s in sonuc if s.startswith("HATA")))
