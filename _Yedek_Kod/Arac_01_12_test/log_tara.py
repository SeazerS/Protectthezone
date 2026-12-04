# -*- coding: utf-8 -*-
# kuyruk calismasinin tum test kayitlarini (her testin log.txt'si) tarar: istisna / derleme hatasi / shader hatasi / uyari gruplari.
# Tekrar eden satirlar (sayilar, yollar, nesne numaralari soyulur) gruplanir; hangi testlerde gorundugu yazilir.
# python log_tara.py <kuyruk kok klasoru, ornek E:\ptz_out\denetim_01_12> [cikti.txt]
import os, re, sys
from collections import defaultdict

kok = sys.argv[1]
cikti = sys.argv[2] if len(sys.argv) > 2 else None
CIDDI = re.compile(r"Exception|error CS\d+|NullReference|IndexOutOfRange|Shader error|Assertion failed|Failed to|Could not|Cannot|\bFATAL\b|Crash|Unhandled", re.I)
UYARI = re.compile(r"warning|Warning|WARNING|missing|Missing|not found|Not found|Unable to|deprecated|obsolete", re.I)
# oyun disindaki bilinen gurultu (derleme uyarilari, paket mesajlari, batch'e ozgu satirlar)
GURULTU = re.compile(r"\[Performance\]|Native extension for|warning CS\d+|Library[\\/]PackageCache|Assembly 'Assets|Reloading assembly|Domain Reload|licen[cs]|Unity Package Manager|\[Package Manager\]|Batchmode|batchmode|Cursor\.lockState", re.I)


def soy(s):
    s = re.sub(r"[A-Za-z]:\\[^\s:()]+", "<yol>", s)
    s = re.sub(r"\(\d+(,\d+)?\)", "(n)", s)
    s = re.sub(r"\b\d+(\.\d+)?\b", "N", s)
    s = re.sub(r"0x[0-9a-fA-F]+", "0xN", s)
    return s.strip()[:220]


ciddi = defaultdict(set)
uyari = defaultdict(set)
ornek = {}
for ad in sorted(os.listdir(kok)):
    f = os.path.join(kok, ad, "log.txt")
    if not os.path.isfile(f):
        continue
    onceki = ""
    for l in open(f, encoding="utf-8", errors="replace"):
        l = l.rstrip()
        if re.match(r"^UnityEngine\.Debug:Log(Warning|Error|Exception)", l.strip()) and onceki:
            # Debug.LogWarning / LogError: asil ileti yigin izinin ustundeki son satir
            k = "[LOG] " + soy(onceki); (ciddi if "Error" in l or "Exception" in l else uyari)[k].add(ad); ornek.setdefault(k, onceki.strip()[:260])
        if l.strip() and not re.match(r"^[\w\.\+<>`]+:[\w\.<>`\+]+ \(.*\)\s*$", l.strip()) and not l.startswith("(Filename:") and not l.startswith("UnityEngine."):
            onceki = l
        if not l or GURULTU.search(l):
            continue
        if CIDDI.search(l):
            k = soy(l); ciddi[k].add(ad); ornek.setdefault(k, l.strip()[:260])
        elif UYARI.search(l):
            k = soy(l); uyari[k].add(ad); ornek.setdefault(k, l.strip()[:260])

cik = []
cik.append("=== CIDDI (istisna / hata) - %d tur" % len(ciddi))
for k, v in sorted(ciddi.items(), key=lambda x: -len(x[1])):
    cik.append("[%d test] %s\n    ornek: %s\n    testler: %s" % (len(v), k, ornek[k], ", ".join(sorted(v)[:8])))
cik.append("")
cik.append("=== UYARI - %d tur" % len(uyari))
for k, v in sorted(uyari.items(), key=lambda x: -len(x[1])):
    cik.append("[%d test] %s\n    testler: %s" % (len(v), ornek[k], ", ".join(sorted(v)[:6])))
yaz = "\n".join(cik)
if cikti:
    open(cikti, "w", encoding="utf-8").write(yaz)
print(yaz[:12000])
