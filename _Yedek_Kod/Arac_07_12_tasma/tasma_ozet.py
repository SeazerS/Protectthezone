# 07.12 gece: TasmaYaz (her testin yazi\<ad>.txt) + TasmaTest (kuyruk\tasma_*\tasma.txt) bulgularini birlestirir.
# Ayni (tur, yol, sayisi ayiklanmis metin) tek satir: en buyuk miktar, kac testte, hangi dil / tuval.
# python tasma_ozet.py <kok> [cikti.txt]     kok: E:\ptz_out\tasma_07_12 (icinde yazi\ ve kuyruk\)
import os, re, sys, glob, collections

kok = sys.argv[1]
cikti = sys.argv[2] if len(sys.argv) > 2 else os.path.join(kok, "tasma_ozet.txt")
DINAMIK = ("HasarSayilari/", "OldurmeEtiketleri/", "KutuIsaretleri/", "VarilIsaretleri/", "/Isaret_", "BossIsareti/", "YankiIsaretleri/")

dosyalar = glob.glob(os.path.join(kok, "yazi", "*.txt")) + glob.glob(os.path.join(kok, "kuyruk", "*", "tasma.txt"))
toplam = {}
taramalar = []
# capraz: bir testte olcek 0 yuzunden olculmeyen yazi baska testte olculduyse kor nokta degil
olculdu = set()
for d in dosyalar:
    for s in open(d, encoding="utf-8", errors="replace").read().splitlines():
        if s.startswith("# olculdu\t"):
            olculdu.add(s.split("\t", 1)[1])
for d in dosyalar:
    test = os.path.basename(d)[:-4] if os.path.basename(d) != "tasma.txt" else os.path.basename(os.path.dirname(d))
    for s in open(d, encoding="utf-8", errors="replace").read().splitlines():
        if s.startswith("# tarama"):
            taramalar.append(f"{test}: {s[2:]}")
            continue
        if not s or s.startswith("#"):
            continue
        p = s.split("\t")
        if len(p) < 10:
            continue
        tur, miktar, sayi, gorunur, dil, tuval, etiket, yol, metin, kutu = p[:10]
        if tur in ("EKRAN", "BINME", "ORTU") and any(x in yol for x in DINAMIK):
            continue
        if tur == "OLCULMEDI" and yol in olculdu:
            continue
        anahtar = (tur, yol, re.sub(r"[0-9]+", "#", metin))
        m = float(miktar.replace(",", "."))
        k = toplam.get(anahtar)
        if k is None:
            k = toplam[anahtar] = {"miktar": m, "testler": set(), "dil": set(), "tuval": set(), "metin": metin, "kutu": kutu, "etiket": etiket, "gorunur": 0}
        if m > k["miktar"]:
            k["miktar"], k["metin"], k["etiket"] = m, metin, etiket
        k["testler"].add(test); k["dil"].add(dil); k["tuval"].add(tuval)
        k["gorunur"] = max(k["gorunur"], int(gorunur))

# ISARET_EKRAN / ISARET_BINME (Fable B2 / B3a): savunma + kutu isaretleri ayri satirda, oteki turlere karismaz
sira = {"OLCEK": -2, "OLCULMEDI": -1,"KUTU": 0, "EKRAN": 1, "ORTU": 2, "BINME": 3, "KUTU_DIKEY": 4, "KESIK": 5, "KUCUK": 6, "KUTU_SIKI": 7,
        "ISARET_EKRAN": 8, "ISARET_BINME": 9}
satirlar = [f"# {len(dosyalar)} dosya, {len(toplam)} tekil bulgu"]
sayac = collections.Counter(k[0] for k in toplam)
satirlar.append("# " + ", ".join(f"{t} {n}" for t, n in sorted(sayac.items(), key=lambda x: sira.get(x[0], 9))))
for (tur, yol, _), k in sorted(toplam.items(), key=lambda x: (sira.get(x[0][0], 9), -x[1]["miktar"])):
    satirlar.append(f"{tur}\t{k['miktar']:.1f}\tg{k['gorunur']}\t{'/'.join(sorted(k['dil']))}\t{','.join(sorted(k['tuval']))}\t{len(k['testler'])} test ({','.join(sorted(k['testler']))[:80]})\t[{k['etiket']}]\t{yol}\t'{k['metin']}'\t{k['kutu']}")
satirlar.append("")
satirlar += ["# " + t for t in taramalar]
open(cikti, "w", encoding="utf-8").write("\n".join(satirlar) + "\n")
print("\n".join(satirlar[:2]), "->", cikti)
