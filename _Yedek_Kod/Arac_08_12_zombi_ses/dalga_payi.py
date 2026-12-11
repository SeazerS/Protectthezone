# -*- coding: utf-8 -*-
# 08.12 statik dalga payi (Unity'siz): Data\*.asset tur adetleri x prefab dongu klibi. Dort tur (polis / asker / kadin / izci kiz) kendi uc dongusune
# esit dagilir (deste), kosucu Ghost_Run, dev Steps. Her dalgada en yaygin tek klibin payi (kapi <= %35) ve eskisi (dort tur Normal.wav).
# python dalga_payi.py <proje kok>
import os, re, sys, glob

P = sys.argv[1] if len(sys.argv) > 1 else r"E:\ptz_snap_C"
TUR = {"Warzombie": "asker", "copzombie": "polis", "Zombiegirl": "kadin", "Girlscout": "izci"}


def guid_ad():
    m = {}
    for yol in glob.glob(os.path.join(P, "Assets", "Prefab", "**", "*.prefab.meta"), recursive=True):
        g = re.search(r"guid: ([0-9a-f]{32})", open(yol, encoding="utf-8").read())
        if g:
            m[g.group(1)] = os.path.basename(yol)[:-len(".prefab.meta")]
    return m


def dongu_klibi(ad):
    yol = glob.glob(os.path.join(P, "Assets", "Prefab", "**", ad + ".prefab"), recursive=True)[0]
    t = open(yol, encoding="utf-8").read()
    # kokteki loop: 1 olan AudioSource'un klibi
    for blok in t.split("--- !u!82 ")[1:]:
        if re.search(r"\n  Loop: 1", blok):
            g = re.search(r"m_audioClip: \{fileID: \d+, guid: ([0-9a-f]{32})", blok)
            if g:
                for mt in glob.glob(os.path.join(P, "Assets", "Audio", "**", "*.meta"), recursive=True):
                    if g.group(1) in open(mt, encoding="utf-8", errors="ignore").read(300):
                        return os.path.basename(mt)[:-5]
    return "?"


def main():
    ga = guid_ad()
    klip = {}
    tum_kotu, tum_eski = 0.0, 0.0
    for yol in sorted(glob.glob(os.path.join(P, "Assets", "Data", "*.asset"))):
        t = open(yol, encoding="utf-8").read()
        bol = t.split("turler:")[1].split("enemyPrefabs:")[0] if "turler:" in t else ""
        satir = re.findall(r"prefab: \{fileID: -?\d+, guid: ([0-9a-f]{32}), type: 3\}\s+adet: (\d+)", bol)
        if not satir:
            continue
        pay, eski, top = {}, {}, 0
        ozet = []
        for g, n in satir:
            n = int(n); ad = ga.get(g, g[:8]); top += n
            if ad not in klip:
                klip[ad] = dongu_klibi(ad)
            ek = klip[ad]
            eski[ek] = eski.get(ek, 0) + n
            tur = next((v for k, v in TUR.items() if ad.startswith(k)), None)
            if tur:
                for i in (1, 2, 3):
                    pay["zombi_%s_%d" % (tur, i)] = pay.get("zombi_%s_%d" % (tur, i), 0) + n / 3
            else:
                pay[ek] = pay.get(ek, 0) + n
            ozet.append("%s x%d" % (ad.split(" ")[0].split("_")[0], n))
        en = max(pay.items(), key=lambda kv: kv[1]); ee = max(eski.items(), key=lambda kv: kv[1])
        tum_kotu = max(tum_kotu, en[1] / top); tum_eski = max(tum_eski, ee[1] / top)
        print("%-8s %3d zombi  en yaygin %-16s %%%4.1f  (eski %-10s %%%4.1f)   %s" % (os.path.basename(yol)[:-6], top, en[0], 100 * en[1] / top, ee[0], 100 * ee[1] / top, ", ".join(ozet)))
    print("en kotu dalga: %%%.1f (eskiden %%%.1f)" % (100 * tum_kotu, 100 * tum_eski))


main()
