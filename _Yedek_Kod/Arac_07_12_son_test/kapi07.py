# -*- coding: utf-8 -*-
# 07.12 yayin kapisi (Fable): (0) kaynakta URP kalite varliklarinin doku kaynaklari bos degil, (1) yayin build_rapor: urun / sirket / ses,
# (2) yayin Assembly-CSharp.dll'de "OtoTest07" yok, (3) DoNotShip zip'e girmez, (4) test ve yayin build'i dosya duzeyinde: beklenen farklar
# disinda ozet (sha1) ayni olmali; level* / sharedassets*.assets / resources.assets'te ayni boyutlu fark ancak TUM farkli baytlar
# "PathID +1" (testteki fazladan MonoScript OtoTest07 yuzunden MonoScript PPtr'lerinin kaymasi) ise AÇIKLANAN sayilir; globalgamemanagers.assets
# boyut farki 0 < test - yayin <= 1024 olmali.
# python kapi07.py <test kok> <yayin kok> [kaynak proje kok, varsayilan E:\ptz_snap]   (kok = derleme_test / derleme_yayin)
import glob, hashlib, os, re, struct, sys

test_kok, yayin_kok = sys.argv[1], sys.argv[2]
kaynak = sys.argv[3] if len(sys.argv) > 3 else r"E:\ptz_snap"
hata = 0
# 10.12: testte fazladan MonoScript sayisi = PathID kaymasi (OtoTest07 + PembeIzleyici07); 07.12'de yalniz OtoTest07 vardi (+1)
KAYMA = 2

def L(s):
    print(s)

def ozet(p):
    h = hashlib.sha1()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()

def agac(oyun):
    exe = [f for f in os.listdir(oyun) if f.endswith(".exe") and not f.startswith("UnityCrashHandler")][0]
    ad = exe[:-4]
    d = {}
    for kok, _, dosyalar in os.walk(oyun):
        for f in dosyalar:
            p = os.path.join(kok, f)
            rel = os.path.relpath(p, oyun).replace(ad + "_Data", "<Data>").replace(ad + "_BurstDebugInformation_DoNotShip", "<DoNotShip>")
            if rel == exe:
                rel = "<exe>"
            d[rel] = p
    return ad, d

# 0) URP kalite varliklari: LOD gecis titresim dokulari bossa player'da her karede NRE (07.12'de Low / Very Low siyah ekran)
urp = sorted(glob.glob(os.path.join(kaynak, "Assets", "Settings", "*_PipelineAsset.asset")))
bos = []
for p in urp:
    t = open(p, encoding="utf-8", errors="replace").read()
    for alan in ("blueNoise64LTex", "bayerMatrixTex"):
        m = re.search(alan + r": \{fileID: (\d+)", t)
        if not m or m.group(1) == "0":
            bos.append(f"{os.path.basename(p)}:{alan}")
ok0 = len(urp) > 0 and not bos
L(("TAMAM" if ok0 else "HATA ") + f" (0) URP kalite varliklari {len(urp)}: bos doku kaynagi {len(bos)} {bos}")
hata += not ok0

# 1) rapor
rap = open(os.path.join(yayin_kok, "build_rapor.txt"), encoding="utf-8").read()
for s in rap.splitlines()[:4]:
    L("rapor: " + s)
ok1 = "urun='Protect The Zone'" in rap and "sirket='WinterAp'" in rap and "ses kapali=False" in rap and "sonuc=Succeeded" in rap
L(("TAMAM" if ok1 else "HATA ") + " (1) yayin raporu: urun / sirket / ses / sonuc")
hata += not ok1
siki = re.search(r"siki varyant=(\S+)", rap)
L(("TAMAM" if siki and siki.group(1) == "False" else "HATA ") + f" yayinda siki varyant kapali: {siki.group(1) if siki else '?'}")
hata += not (siki and siki.group(1) == "False")

yad, yayin = agac(os.path.join(yayin_kok, "oyun"))
tad, test = agac(os.path.join(test_kok, "oyun"))

# 2) kanca yayinda yok
dll = yayin.get(os.path.join("<Data>", "Managed", "Assembly-CSharp.dll"))
b = open(dll, "rb").read() if dll else b""
n = sum(b.count(s.encode()) + b.count(s.encode("utf-16-le")) for s in ("OtoTest07", "PembeIzleyici07"))
tb = open(test[os.path.join("<Data>", "Managed", "Assembly-CSharp.dll")], "rb").read()
tn = tb.count(b"OtoTest07") + tb.count(b"PembeIzleyici07")
L(("TAMAM" if dll and n == 0 and tn > 0 else "HATA ") + f" (2) yayin Assembly-CSharp.dll 'OtoTest07 / PembeIzleyici07' {n} eslesme (test dll'de {tn})")
hata += not (dll and n == 0 and tn > 0)

# 3) DoNotShip
dns = [k for k in yayin if k.startswith("<DoNotShip>")]
L(f"BILGI (3) DoNotShip dosyasi {len(dns)} (zip'e alinmayacak)")

# 4) fark
bekl = re.compile(r"^(<Data>[\\/](Managed[\\/]Assembly-CSharp\.dll|globalgamemanagers(\.assets)?(\.resS)?|app\.info|RuntimeInitializeOnLoads\.json|ScriptingAssemblies\.json|boot\.config)|<DoNotShip>.*|<exe>)$")
pathid_aday = re.compile(r"^<Data>[\\/](level\d+|sharedassets\d+\.assets|resources\.assets)$")

def farkli_baytlar(a, y):
    out = []
    P = 1 << 16
    for c in range(0, len(a), P):
        if a[c:c + P] == y[c:c + P]:
            continue
        for i in range(c, min(c + P, len(a))):
            if a[i] != y[i]:
                out.append(i)
    return out

def pathid_kaymasi(tp, yp):
    """(tamam, aciklama). Kural (Fable): ayni boyut; her farkli bayt 4'e hizali bir int64 icinde, test - yayin = +1 (int64 olarak);
    onundeki int32 iki build'de ayni, sifirdan farkli ve dosya icinde tek deger."""
    a, y = open(tp, "rb").read(), open(yp, "rb").read()
    if len(a) != len(y):
        return False, "boyut farkli"
    fark = farkli_baytlar(a, y)
    if not fark:
        return True, "fark yok"
    kapsanan = set()
    yerler, onekler, degerler = [], set(), []
    for o in fark:
        if o in kapsanan:
            continue
        bulundu = False
        s0 = o - (o % 4)
        for s in (s0, s0 - 4):
            if s < 4 or s + 8 > len(a):
                continue
            ta, ya = struct.unpack_from("<q", a, s)[0], struct.unpack_from("<q", y, s)[0]
            # testte KAYMA fazladan MonoScript: PPtr'ler hangi fazla betigin ardindaysa +1 .. +KAYMA kayar (10.12: iki betik -> +1 ve +2 birlikte)
            if not (1 <= ta - ya <= KAYMA):
                continue
            fa, fy = struct.unpack_from("<i", a, s - 4)[0], struct.unpack_from("<i", y, s - 4)[0]
            if fa != fy or fa == 0:
                continue
            for k in range(s, s + 8):
                kapsanan.add(k)
            yerler.append(s)
            onekler.add(fa)
            degerler.append(ya)
            bulundu = True
            break
        if not bulundu:
            return False, f"@{o}: +1..+{KAYMA} PathID kaymasi degil"
    if len(onekler) != 1:
        return False, f"onek int32 tek deger degil: {sorted(onekler)[:6]}"
    return True, f"PathID +1..+{KAYMA}: {len(yerler)} konum, farkli bayt {len(fark)}, fileID {onekler.pop()}, yayin PathID {min(degerler)}..{max(degerler)}"

ayni = farkli_bek = aciklanan = 0
sorun = []
for k in sorted(set(yayin) | set(test)):
    if k not in yayin or k not in test:
        if not k.startswith("<DoNotShip>"):
            sorun.append(f"yalniz {'yayinda' if k in yayin else 'testte'}: {k}")
        continue
    if ozet(yayin[k]) == ozet(test[k]):
        ayni += 1
    elif bekl.match(k):
        farkli_bek += 1
        L(f"     beklenen fark: {k} ({os.path.getsize(test[k])} -> {os.path.getsize(yayin[k])} bayt)")
    elif pathid_aday.match(k):
        ok, ne = pathid_kaymasi(test[k], yayin[k])
        if ok:
            aciklanan += 1
            L(f"     AÇIKLANAN (PathID +1..+{KAYMA}): {k} {ne}")
        else:
            sorun.append(f"BEKLENMEYEN FARK: {k} ({os.path.getsize(test[k])} -> {os.path.getsize(yayin[k])} bayt) {ne}")
    else:
        sorun.append(f"BEKLENMEYEN FARK: {k} ({os.path.getsize(test[k])} -> {os.path.getsize(yayin[k])} bayt)")
# globalgamemanagers.assets icerik denetimsiz beklenen listede: boyutu da sinirla (URP kalite varliklari bu dosyada olabilir)
gg = os.path.join("<Data>", "globalgamemanagers.assets")
if gg in test and gg in yayin:
    df = os.path.getsize(test[gg]) - os.path.getsize(yayin[gg])
    L(f"     globalgamemanagers.assets boyut farki (test - yayin) {df} bayt")
    if not (0 < df <= 1024):
        sorun.append(f"globalgamemanagers.assets boyut farki {df} (beklenen 0 < fark <= 1024)")
else:
    sorun.append("globalgamemanagers.assets eksik")
for s in sorun:
    L("     " + s)
L(("TAMAM" if not sorun else "HATA ") + f" (4) dosya farki: ayni {ayni}, beklenen fark {farkli_bek}, aciklanan {aciklanan}, sorun {len(sorun)}")
hata += bool(sorun)

def varyant(log):
    out = []
    if os.path.exists(log):
        for s in open(log, encoding="utf-8", errors="replace"):
            m = re.search(r"Compiling shader \"([^\"]+)\" pass \"([^\"]*)\" \((\w+)\)", s)
            if m:
                out.append(m.groups())
    return out
tv, yv = varyant(os.path.join(test_kok, "build_log.txt")), varyant(os.path.join(yayin_kok, "build_log.txt"))
L(f"BILGI build log shader derleme satiri: test {len(tv)}, yayin {len(yv)}")
boy = sum(os.path.getsize(p) for k, p in yayin.items() if not k.startswith("<DoNotShip>"))
L(f"BILGI yayin boyutu (DoNotShip haric): {boy / 1048576:.1f} MB, dosya {sum(1 for k in yayin if not k.startswith('<DoNotShip>'))}")
L(f"BITTI hata={hata}")
sys.exit(1 if hata else 0)
