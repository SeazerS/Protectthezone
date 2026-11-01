"""C# / shader yorumlarini kaldirir (metinlere, interpolasyonlara dokunmadan) ya da sayar / doker.
Kullanim: python yorum.py <proje_koku> say|dok|uygula [cikti]"""
import os, re, sys, json

kok, mod = sys.argv[1], sys.argv[2]
A = os.path.join(kok, "Assets")
KLASORLER = [os.path.join(A, "Script"), os.path.join(A, "Editor"), os.path.join(A, "Material", "Shader")]


def dosyalar():
    for k in KLASORLER:
        for d, _, fs in os.walk(k):
            for f in sorted(fs):
                if f.endswith((".cs", ".shader")):
                    yield os.path.join(d, f)


def ayristir(s):
    """(yorumsuz_metin, yorum_satirlari_kumesi, yorum_parcalari[(satir, metin)], metin_literalleri[])"""
    out, yorum_sat, parcalar, literaller = [], set(), [], []
    i, n, satir = 0, len(s), 0
    yigin = []          # interpolasyonlu metinler: [verbatim, derinlik]
    mod = "kod"

    def kopyala(j):
        nonlocal i, satir
        parca = s[i:j]
        satir += parca.count("\n")
        out.append(parca)
        i = j

    while i < n:
        c = s[i]
        if mod == "imetin":
            verb = yigin[-1][0]
            bas = i
            if c == "{":
                if s.startswith("{{", i):
                    kopyala(i + 2); continue
                kopyala(i + 1); mod = "kod"; yigin[-1][1] = 0; continue
            if c == "}" and s.startswith("}}", i):
                kopyala(i + 2); continue
            if verb:
                if c == '"':
                    if s.startswith('""', i):
                        kopyala(i + 2); continue
                    kopyala(i + 1); yigin.pop(); mod = "kod"; continue
            else:
                if c == "\\":
                    kopyala(i + 2); continue
                if c == '"':
                    kopyala(i + 1); yigin.pop(); mod = "kod"; continue
            kopyala(i + 1); continue

        # --- kod
        if yigin and c == "{":
            yigin[-1][1] += 1; kopyala(i + 1); continue
        if yigin and c == "}":
            if yigin[-1][1] == 0:
                kopyala(i + 1); mod = "imetin"; continue
            yigin[-1][1] -= 1; kopyala(i + 1); continue
        if s.startswith("//", i):
            j = s.find("\n", i)
            j = n if j < 0 else j
            yorum_sat.add(satir); parcalar.append((satir, s[i:j]))
            i = j; continue
        if s.startswith("/*", i):
            j = s.find("*/", i + 2)
            j = n if j < 0 else j + 2
            ic = s[i:j]
            for k in range(ic.count("\n") + 1):
                yorum_sat.add(satir + k)
            parcalar.append((satir, ic))
            out.append("\n" * ic.count("\n")); satir += ic.count("\n")
            i = j; continue
        if s.startswith('$@"', i) or s.startswith('@$"', i):
            yigin.append([True, 0]); kopyala(i + 3); mod = "imetin"; continue
        if s.startswith('$"', i):
            yigin.append([False, 0]); kopyala(i + 2); mod = "imetin"; continue
        if s.startswith('@"', i):
            j = i + 2
            while True:
                k = s.find('"', j)
                if k < 0: k = n; break
                if s.startswith('""', k): j = k + 2; continue
                break
            literaller.append(s[i:k + 1]); kopyala(k + 1); continue
        if c == '"':
            j = i + 1
            while j < n and s[j] != '"':
                j += 2 if s[j] == "\\" else 1
            literaller.append(s[i:j + 1]); kopyala(j + 1); continue
        if c == "'":
            j = i + 1
            while j < n and s[j] != "'" and s[j] != "\n":
                j += 2 if s[j] == "\\" else 1
            literaller.append(s[i:j + 1]); kopyala(j + 1); continue
        kopyala(i + 1)
    return "".join(out), yorum_sat, parcalar, literaller


def temizle(yeni, yorum_sat):
    satirlar = yeni.split("\n")
    sonuc = []
    for k, l in enumerate(satirlar):
        if k in yorum_sat:
            if l.strip() == "":
                continue
            l = l.rstrip()
        sonuc.append(l)
    # bos satir tekrarlarini, '{' sonrasi ve '}' oncesi bos satirlari kaldir
    son = []
    for l in sonuc:
        if l.strip() == "":
            if not son or son[-1].strip() == "" or son[-1].rstrip().endswith("{"):
                continue
        if l.strip().startswith("}") and son and son[-1].strip() == "":
            son.pop()
        son.append(l)
    while son and son[0].strip() == "":
        son.pop(0)
    while son and son[-1].strip() == "" and len(son) > 1:
        son.pop()
    return "\n".join(son)


def oku(yol):
    ham = open(yol, "rb").read()
    bom = ham.startswith(b"\xef\xbb\xbf")
    metin = ham.decode("utf-8-sig")
    crlf = "\r\n" in metin
    return metin.replace("\r\n", "\n"), bom, crlf


def yaz(yol, metin, bom, crlf):
    if crlf:
        metin = metin.replace("\n", "\r\n")
    with open(yol, "wb") as f:
        f.write((b"\xef\xbb\xbf" if bom else b"") + metin.encode("utf-8"))


toplam = 0
rapor = []
dok = []
for yol in dosyalar():
    metin, bom, crlf = oku(yol)
    yeni, ys, parcalar, lit = ayristir(metin)
    rel = os.path.relpath(yol, kok).replace("\\", "/")
    toplam += len(ys)
    rapor.append((len(ys), rel))
    if mod == "dok":
        dok.append("##### " + rel)
        satirlar = metin.split("\n")
        for sat, p in parcalar:
            dok.append("  [%d] %s" % (sat + 1, p.strip()[:150]))
    if mod == "uygula":
        temiz = temizle(yeni, ys)
        # dogrulama 1: metin literalleri ayni kalmali
        _, _, _, lit2 = ayristir(temiz)
        if lit != lit2:
            print("!! LITERAL FARKI, yazilmadi:", rel); continue
        # dogrulama 2: kalan her satir, orijinalde bir satirin basi olmali (ortada /* */ yoksa)
        ham_sat = set(l.rstrip() for l in metin.split("\n"))
        bas_kume = [l.rstrip() for l in metin.split("\n")]
        for l in temiz.split("\n"):
            if l.strip() and l.rstrip() not in ham_sat and not any(b.startswith(l.rstrip()) for b in bas_kume):
                print("!! beklenmeyen satir", rel, repr(l[:80])); break
        # dogrulama 3: yorumsuz hali tekrar islenince degismemeli
        if ayristir(temiz)[1]:
            print("!! hala yorum var:", rel)
        yaz(yol, temiz + ("\n" if metin.endswith("\n") else ""), bom, crlf)

if mod == "say":
    for s, r in sorted(rapor, reverse=True):
        print("%5d  %s" % (s, r))
    print("TOPLAM yorum satiri:", toplam, " dosya:", len(rapor))
if mod == "dok":
    open(sys.argv[3], "w", encoding="utf-8").write("\n".join(dok))
    print("dokuldu:", sys.argv[3])
if mod == "uygula":
    print("uygulandi, dosya:", len(rapor), " kaldirilan yorum satiri:", toplam)
