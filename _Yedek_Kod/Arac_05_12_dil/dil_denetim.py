# -*- coding: utf-8 -*-
# 05.12: dil denetimi. Koddaki Dil.T / Dil.F anahtarlari tabloda var mi, yer tutucular ({0}) uyusuyor mu, ayni anahtara iki ceviri,
# sarilmadan kalan Turkce harfli yazilar (Debug / yorum / anahtar olanlar haric, elle bakilir). python dil_denetim.py [--hepsi]
import os, re, sys, glob, collections
sys.stdout.reconfigure(encoding="utf-8")
KOK = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ASSETS = os.path.join(KOK, "Assets")
TR_HARF = re.compile(r"[ÇĞİÖŞÜçğıöşüÂâÎî]")


def kac_coz(s):
    out, i = [], 0
    while i < len(s):
        c = s[i]
        if c == "\\" and i + 1 < len(s):
            n = s[i + 1]
            if n == "u" and i + 5 < len(s):
                out.append(chr(int(s[i + 2:i + 6], 16))); i += 6; continue
            out.append({"n": "\n", "t": "\t", "r": "\r", "0": "\0", '"': '"', "'": "'", "\\": "\\"}.get(n, n)); i += 2; continue
        out.append(c); i += 1
    return "".join(out)


def tablo():
    t, kaynak, cakisma = {}, {}, []
    for p in sorted(glob.glob(os.path.join(ASSETS, "Resources", "Dil", "*.txt"))):
        for no, satir in enumerate(open(p, encoding="utf-8-sig").read().split("\n"), 1):
            satir = satir.rstrip("\r")
            if not satir or satir.startswith("#"): continue
            if "\t" not in satir:
                print("BICIM %s:%d sekme yok: %r" % (os.path.basename(p), no, satir[:60])); continue
            a, b = satir.split("\t", 1)
            tr = kac_coz(a.replace("\\t", "\t")); en = kac_coz(b)
            if tr in t and t[tr] != en: cakisma.append((tr, t[tr], en, kaynak[tr], os.path.basename(p)))
            if tr not in t: t[tr] = en; kaynak[tr] = os.path.basename(p)
    return t, kaynak, cakisma


LIT = r'"((?:[^"\\\n]|\\.)*)"'
CAGRI = re.compile(r'\bDil\.(T|F)\(\s*(\$?@?)' + LIT)


def yer_tutucu(s):
    return sorted(set(re.findall(r"\{(\d+)(?:[:,][^}]*)?\}", s)))


def main():
    hepsi = "--hepsi" in sys.argv
    t, kaynak, cakisma = tablo()
    print("tablo: %d anahtar" % len(t))
    for c in cakisma: print("CAKISMA %r: %r (%s) / %r (%s)" % (c[0], c[1], c[3], c[2], c[4]))
    eksik, kullanilan, yanlis = collections.defaultdict(list), set(), []
    sarilmamis = []
    for p in glob.glob(os.path.join(ASSETS, "**", "*.cs"), recursive=True):
        if any(k in p for k in ("\\Editor\\", "\\Plugins\\", "TextMesh Pro", "OccaSoftware", "Standard Assets")): continue
        rel = os.path.relpath(p, ASSETS)
        for no, satir in enumerate(open(p, encoding="utf-8-sig").read().split("\n"), 1):
            for m in CAGRI.finditer(satir):
                tur, on, ham = m.group(1), m.group(2), m.group(3)
                if on: yanlis.append((rel, no, "Dil.%s icinde $/@ yazi" % tur)); continue
                k = kac_coz(ham); kullanilan.add(k)
                if k not in t:
                    if TR_HARF.search(k) or re.search(r"[A-Za-z]{2,}", k): eksik[k].append("%s:%d" % (rel, no))
                elif tur == "F" and yer_tutucu(k) != yer_tutucu(t[k]):
                    yanlis.append((rel, no, "yer tutucu %s / %s: %r" % (yer_tutucu(k), yer_tutucu(t[k]), k)))
                elif tur == "T" and yer_tutucu(t[k]) and not yer_tutucu(k):
                    yanlis.append((rel, no, "T ile cevirinin {n}'i var: %r" % k))
            # sarilmamis Turkce harfli yazi
            s = satir.strip()
            if s.startswith("//") or "Debug.Log" in s or s.startswith("[Tooltip") or s.startswith("[Header") or s.startswith("[Menu"): continue
            temiz = CAGRI.sub("", satir)
            for m in re.finditer(LIT, temiz):
                if TR_HARF.search(m.group(1)): sarilmamis.append("%s:%d  %s" % (rel, no, m.group(0)[:90]))
    print("\nKODDA OLUP TABLODA OLMAYAN: %d" % len(eksik))
    for k, yer in sorted(eksik.items()): print("  %r  <- %s" % (k[:80], ", ".join(yer[:3])))
    print("\nYANLIS KULLANIM: %d" % len(yanlis))
    for y in yanlis: print("  %s:%d %s" % y)
    print("\nSARILMAMIS TURKCE HARFLI YAZI: %d" % len(sarilmamis))
    for s in sarilmamis[: (10000 if hepsi else 120)]: print("  " + s)
    kullanilmayan = [k for k in t if k not in kullanilan]
    print("\nTABLODA OLUP KODDA DOGRUDAN GECMEYEN: %d (sahne / veri yazilari bunlardan)" % len(kullanilmayan))
    if hepsi:
        for k in kullanilmayan: print("  %r (%s)" % (k[:70], kaynak[k]))


main()
