# -*- coding: utf-8 -*-
# 08.12 Fable B: fener bot matrisi ozeti ve kapilari. DengeBot (-dbFener 0|1) ciktilarini okur.
# python bot_ozet.py --yeni <kuyruk kok> [--yeni ...] --taban <kuyruk kok> [--taban ...] [--cikti ozet.txt]
# Kosu adi: <yeni|taban>_<k|s>_<kolay|orta|kabus>_f<0|1>_t<tohum> (liste_08_12_fener_matris_*.txt). Ad bicimi tutmazsa sonuc.txt basligindan okunur.
import argparse, glob, os, re, statistics, sys

sys.stdout.reconfigure(encoding="utf-8")


def oku(yol):
    s = open(yol, encoding="utf-8-sig", errors="replace").read()
    bas = re.search(r"SAHNE (\S+) ZORLUK (\S+) .*?tohum (\d+)(?: fener (-?\d+))?", s)
    if not bas:
        return None
    k = {"yol": yol, "sahne": "k" if "Karantina" in bas.group(1) else "s", "zorluk": bas.group(2).replace("Â", "A").replace("â", "a"), "tohum": int(bas.group(3)),
         "fener": int(bas.group(4)) if bas.group(4) is not None else -1, "dalgalar": [], "sonuc": None}
    for satir in s.splitlines():
        p = satir.split("\t")
        if p[0] == "FENER" and p[1] != "dalga":
            k["dalgalar"].append({"dalga": int(p[1]), "sure": float(p[2]), "kamasma": int(p[3]), "kamasik": float(p[4]), "jen_vurus": int(p[5]),
                                  "kayip": float(p[6]), "atis": int(p[7]), "golge": int(p[8]), "golge_isik": float(p[9]), "golge_karanlik": float(p[10]),
                                  "golge_fener": float(p[11]), "golge_atis": int(p[12]), "golge_carpan": float(p[13]), "fener_acik": float(p[14]),
                                  "pil_en_dusuk": float(p[15]), "pil_omru": float(p[16])})
        elif p[0] == "FENERSONUC":
            d = dict(zip(p[1::2], p[2::2]))
            k["sonuc"] = d.get("sonuc")
            k["son_dalga"] = int(d.get("dalga", "0"))
            k["sure"] = float(d.get("sure_sn", "0"))
            k["pil_donguleri"] = [float(x) for x in d.get("pil_donguleri", "").split("/") if x]
    if k["sonuc"] is None:
        return None
    for alan in ("kayip", "jen_vurus", "atis", "golge", "golge_atis", "kamasma", "kamasik", "golge_isik", "golge_karanlik", "golge_fener"):
        k[alan] = sum(d[alan] for d in k["dalgalar"])
    return k


def topla(kokler, surum):
    out = []
    for kok in kokler:
        for y in glob.glob(os.path.join(kok, "*", "sonuc.txt")):
            k = oku(y)
            if k is None:
                print("OKUNAMADI", y); continue
            k["surum"] = surum
            out.append(k)
    return out


def ort(xs):
    xs = list(xs)
    return statistics.mean(xs) if xs else float("nan")


def sec(liste, **kw):
    return [k for k in liste if all(k.get(a) == b for a, b in kw.items())]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--yeni", action="append", default=[])
    ap.add_argument("--taban", action="append", default=[])
    ap.add_argument("--cikti", default=None)
    a = ap.parse_args()
    satirlar = []
    def yaz(s=""):
        print(s); satirlar.append(s)

    yeni, taban = topla(a.yeni, "yeni"), topla(a.taban, "taban")
    hepsi = yeni + taban
    yaz(f"kosu: yeni {len(yeni)}, taban {len(taban)}")
    yaz("surum\tharita\tzorluk\tfener\ttohum\tsonuc\tdalga\tsure_sn\tkayip\tjen_vurus\tatis\tgolge\tgolge_atis\tgolge_carpan\tkamasma\tkamasik_sn\tgolge_isik/karanlik/fener_sn\tpil_donguleri")
    for k in sorted(hepsi, key=lambda x: (x["surum"], x["sahne"], x["zorluk"], x["fener"], x["tohum"])):
        gc = [d["golge_carpan"] for d in k["dalgalar"] if d["golge_atis"] > 0]
        yaz(f'{k["surum"]}\t{k["sahne"]}\t{k["zorluk"]}\t{k["fener"]}\t{k["tohum"]}\t{k["sonuc"]}\t{k["son_dalga"]}\t{k["sure"]:.0f}\t{k["kayip"]:.2f}\t{k["jen_vurus"]}\t'
            f'{k["atis"]}\t{k["golge"]}\t{k["golge_atis"]}\t{ort(gc):.2f}\t{k["kamasma"]}\t{k["kamasik"]:.0f}\t{k["golge_isik"]:.0f}/{k["golge_karanlik"]:.0f}/{k["golge_fener"]:.0f}\t'
            f'{"/".join("%.0f" % x for x in k.get("pil_donguleri", []))}')
    yaz()
    kapilar = []

    def kapi(ad, ok, ayrinti):
        kapilar.append((ad, ok))
        yaz(f'{"TAMAM" if ok else "HATA "} {ad}: {ayrinti}')

    # bot mermisi bitince kaybediyor (kutu toplamiyor): toplam hasar kaybedenlerde hep ~1. Esli kosularin IKISININ DE bitirdigi dalgalar
    # ("ortak dalgalar") uzerinden de olculur; golgeye atis golge basina.
    def bitirdigi(k):
        return k["son_dalga"] if k["sonuc"] == "KAZANDI" else k["son_dalga"] - 1

    def ortak_top(a_, b_, alan):
        n = min(bitirdigi(a_), bitirdigi(b_))
        sa = sum(d[alan] for d in a_["dalgalar"] if d["dalga"] <= n)
        sb = sum(d[alan] for d in b_["dalgalar"] if d["dalga"] <= n)
        return sa, sb, n

    def esle(A, B):
        bt = {k["tohum"]: k for k in B}
        return [(k, bt[k["tohum"]]) for k in A if k["tohum"] in bt]

    def oran_yaz(ciftler, alan, bolen=None):
        sa = sb = 0.0; ns = []
        for a_, b_ in ciftler:
            x, y, n = ortak_top(a_, b_, alan)
            if bolen:
                gx, gy, _ = ortak_top(a_, b_, bolen)
                x = x / max(1, gx); y = y / max(1, gy)
            sa += x; sb += y; ns.append(n)
        return (sa / sb if sb > 1e-6 else float("nan")), sa / max(1, len(ciftler)), sb / max(1, len(ciftler)), ns

    ORTA = "ORTA"
    for h, ad in (("k", "Karantina"), ("s", "Sehir")):
        y1 = sec(yeni, sahne=h, zorluk=ORTA, fener=1); t1 = sec(taban, sahne=h, zorluk=ORTA, fener=1)
        y0 = sec(yeni, sahne=h, zorluk=ORTA, fener=0)
        # 1) fener acik bot: jenerator hasari tabanin -%25..+%10'u
        if y1 and t1:
            r = ort(k["kayip"] for k in y1) / max(1e-6, ort(k["kayip"] for k in t1))
            ro, oa, ob, ns = oran_yaz(esle(y1, t1), "kayip")
            # 10.12 Fable: kullanici guclu kamastirmayi istedi, kolaylasma serbest: kapi yalniz ust sinir 1.15; 0.75 alti BILGI
            ok = (ro <= 1.15) if ro == ro else (r <= 1.15)
            kapi(f"{ad} ORTA fener acik: jenerator hasari tabana gore", ok,
                 f'ortak dalgalarda {oa:.2f} / {ob:.2f} = {ro:.2f} (dalga {ns}); toplam {ort(k["kayip"] for k in y1):.2f} / {ort(k["kayip"] for k in t1):.2f} = {r:.2f}; '
                 f'dayanma {ort(k["sure"] for k in y1):.0f} / {ort(k["sure"] for k in t1):.0f} sn, dalga {ort(k["son_dalga"] for k in y1):.1f} / {ort(k["son_dalga"] for k in t1):.1f} (kapi <= 1.15)')
            if (ro if ro == ro else r) < 0.75:
                yaz(f"BILGI {ad} ORTA fener acik: oran {(ro if ro == ro else r):.2f} < 0.75, oyun feneri kullanana belirgin kolaylasti (kolaylasma serbest)")
        else:
            yaz(f"EKSIK {ad} ORTA fener acik yeni {len(y1)} taban {len(t1)}")
        # 2) fener kapali bot: jenerator hasari >= +%20 ya da golgeye harcanan mermi >= +%60 (yeni kod, fener acik bota gore)
        if y0 and y1:
            c = esle(y0, y1)
            rk, ka, kb, ns = oran_yaz(c, "kayip")
            rg, ga, gb, _ = oran_yaz(c, "golge_atis", "golge")
            rk_t = ort(k["kayip"] for k in y0) / max(1e-6, ort(k["kayip"] for k in y1))
            rg_t = ort(k["golge_atis"] / max(1, k["golge"]) for k in y0) / max(1e-6, ort(k["golge_atis"] / max(1, k["golge"]) for k in y1))
            ok = (rk == rk and rk >= 1.20) or (rg == rg and rg >= 1.60)
            kapi(f"{ad} ORTA fener kapali bot fener acik bota gore", ok,
                 f"ortak dalgalarda (dalga {ns}) jenerator hasari x{rk:.2f} (>= 1.20) | golge basina atis {ga:.1f} / {gb:.1f} = x{rg:.2f} (>= 1.60); "
                 f"tum kosu: hasar x{rk_t:.2f}, golge basina atis x{rg_t:.2f}; dayanma {ort(k['sure'] for k in y0):.0f} / {ort(k['sure'] for k in y1):.0f} sn")
        else:
            yaz(f"EKSIK {ad} ORTA fener kapali yeni {len(y0)} / acik {len(y1)}")
        # pil: en yogun ORTA dalgada dolu pil >= 75 sn (dalga hiziyla hesaplanan omur; gercek bitis donguleri de yazilir)
        if y1:
            omurler = [(d["pil_omru"], k["tohum"], d["dalga"], d["kamasma"], d["fener_acik"]) for k in y1 for d in k["dalgalar"] if d["fener_acik"] >= 20 and d["kamasma"] > 0]
            if omurler:
                en = min(omurler)
                donguler = [x for k in y1 for x in k.get("pil_donguleri", [])]
                kapi(f"{ad} ORTA en yogun dalgada dolu pil", en[0] >= 75,
                     f"en kisa {en[0]:.0f} sn (tohum {en[1]} dalga {en[2]}: {en[3]} kamasma / {en[4]:.0f} sn acik); gercek bitisler {'/'.join('%.0f' % x for x in donguler) or 'yok'}")
    # 3) KOLAY fenersiz bot iki haritayi kazanir
    kolay = sec(yeni, zorluk="KOLAY", fener=0)
    if kolay:
        kapi("KOLAY fenersiz bot iki haritayi kazanir", all(k["sonuc"] == "KAZANDI" for k in kolay) and {k["sahne"] for k in kolay} == {"k", "s"},
             ", ".join(f'{k["sahne"]}/t{k["tohum"]} {k["sonuc"]} (dalga {k["son_dalga"]})' for k in kolay))
    else:
        yaz("EKSIK KOLAY fenersiz")
    # 4) KABUS fener acik bot tabandan > %10 kotu degil (ikisi kazandiysa hasar, degilse dayanma suresi)
    for h, ad in (("k", "Karantina"), ("s", "Sehir")):
        y = {k["tohum"]: k for k in sec(yeni, sahne=h, zorluk="KABUS", fener=1)}
        t = {k["tohum"]: k for k in sec(taban, sahne=h, zorluk="KABUS", fener=1)}
        ortak = sorted(set(y) & set(t))
        if not ortak:
            yaz(f"EKSIK {ad} KABUS fener acik yeni {len(y)} taban {len(t)}"); continue
        ayr, iyi = [], True
        for s in ortak:
            a_, b_ = y[s], t[s]
            if a_["sonuc"] == "KAZANDI" and b_["sonuc"] == "KAZANDI":
                ok = a_["kayip"] <= 1.10 * b_["kayip"]; ayr.append(f't{s} ikisi kazandi, hasar {a_["kayip"]:.2f} / {b_["kayip"]:.2f}')
            else:
                ok = a_["sure"] >= 0.90 * b_["sure"] and a_["son_dalga"] >= b_["son_dalga"] - 0
                ayr.append(f't{s} {a_["sonuc"]} d{a_["son_dalga"]} {a_["sure"]:.0f} sn / taban {b_["sonuc"]} d{b_["son_dalga"]} {b_["sure"]:.0f} sn')
            iyi = iyi and ok
        kapi(f"{ad} KABUS fener acik tabandan %10'dan fazla kotu degil", iyi, "; ".join(ayr))
    yaz()
    yaz(f"KAPI: {sum(1 for _, o in kapilar if o)} / {len(kapilar)} tamam")
    if a.cikti:
        open(a.cikti, "w", encoding="utf-8").write("\n".join(satirlar) + "\n")


if __name__ == "__main__":
    main()
