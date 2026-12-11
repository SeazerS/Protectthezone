# 07-08.12 cila turu: kuyruk listesi uretir (Fable kapisi).
# python cila_liste.py <cikti kok> [kip]
#   kip duman: yalniz yeni olcum testleri + beklentisi guncellenen iki test -> liste_07_12_cila_duman.txt
#   kip tam (varsayilan): 07_12f son kapisinin 32'si + yeni olcumler + dokunulan sistemlerin testleri -> liste_07_12_cila.txt
import os, sys
kok = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_22_11_denetim"
cikti = sys.argv[1]
kip = sys.argv[2] if len(sys.argv) > 2 else "tam"
kaynak = {}
for ad, eski in (("liste_07_12_tasma_son.txt", r"E:\ptz_out\tasma_07_12c"), ("liste_07_12_fable.txt", r"E:\ptz_out\tasma_07_12d")):
    for s in open(os.path.join(kok, ad), encoding="utf-8").read().splitlines():
        if s.strip() and not s.startswith("#"):
            p = s.split("|")
            p[4] = p[4].replace(eski, cikti)
            kaynak[p[0]] = p

KS = r"Arac_07_12_tasma\KenarSupurmeTest.cs"
kaynak["kenar_tr"] = ["kenar_tr", KS, "KenarSupurmeTest.Run", "-ksOut", "-dil tr", "25"]
kaynak["kenar_en"] = ["kenar_en", KS + r",Arac_05_12_dil\DilEksikYaz.cs", "KenarSupurmeTest.Run", "-ksOut",
                      r"-dil en -dilEksikOut E:\ptz_out\dil_05_12_eksik\kenar_en.txt", "25"]
DT = r"Arac_07_12_tasma\DuyuruTabloOlc.cs"
kaynak["duyuru_tr"] = ["duyuru_tr", DT, "DuyuruTabloOlc.Run", "-dtOut", "-dil tr", "15"]
kaynak["duyuru_en"] = ["duyuru_en", DT, "DuyuruTabloOlc.Run", "-dtOut", "-dil en", "15"]
# yeni olcumler (CilaOlcum: U1 menu, U2-U6 / F1-F5 oyun)
CO = r"Arac_07_12_cila\CilaOlcum.cs"
kaynak["cila_oyun_tr"] = ["cila_oyun_tr", CO, "CilaOlcum.Oyun", "-coOut", "-dil tr", "30"]
kaynak["cila_oyun_en"] = ["cila_oyun_en", CO, "CilaOlcum.Oyun", "-coOut", "-dil en", "30"]
kaynak["cila_menu_tr"] = ["cila_menu_tr", CO, "CilaOlcum.Menu", "-coOut", "-dil tr", "15"]
kaynak["cila_menu_en"] = ["cila_menu_en", CO, "CilaOlcum.Menu", "-coOut", "-dil en", "15"]
# 08.12 Fable: U2 Sehir'de de (jenerator panelli ust bant)
kaynak["cila_sehir_tr"] = ["cila_sehir_tr", CO, "CilaOlcum.Sehir", "-coOut", "-dil tr", "15"]
kaynak["cila_sehir_en"] = ["cila_sehir_en", CO, "CilaOlcum.Sehir", "-coOut", "-dil en", "15"]
# U4: kart acikken ucgen sayan iki test (beklenti kosudan once guncellendi)
kaynak["kosuvaril"] = ["kosuvaril", r"Arac_19_11_kosu_varil\KosuVarilTest.cs", "KosuVarilTest.Run", "-kvOut", "", "25"]

SON3 = ["akis_en", "tasma_tr", "tasma_en", "tasma_tr_uzun", "tasma_en_uzun", "hud_uzun", "hud_en_uzun", "elektrik_uzun", "elektrik_en_uzun",
        "ipucu_tr_uzun", "ipucu_en_uzun", "oyunici", "oyunici_en", "oyunici_uzun", "oyunici_en_uzun", "sonmermi_k_en", "uidurum_k",
        "fener_en_uzun", "menu", "ayar_en", "dil", "alarmtus"]
YENI = ["cila_oyun_tr", "cila_oyun_en", "cila_menu_tr", "cila_menu_en", "cila_sehir_tr", "cila_sehir_en"]
tam = kip in ("tam", "tam_tekrar")
if kip == "duman":
    # 08.12 Fable: duman yalniz degisenler (U1, U2, F5 dinlenme, F3 + F3F4, U4 nisan, PatlayiciTest yoklamasi)
    ADLAR, bomba, ad_dosya = YENI + ["patlayici_test"], False, "liste_07_12_cila_duman.txt"
    baslik = "# 08.12 cila turu DUMAN 2: Fable kararlari sonrasi degisenler (CilaOlcum menu / oyun / sehir + PatlayiciTest)"
else:
    # uzun suren once: kenar supurme, akis, cila oyun
    ADLAR = (["kenar_tr", "kenar_en", "cila_oyun_tr", "cila_oyun_en"] + SON3 + ["hud", "hud_en", "elektrik", "elektrik_en", "duyuru_tr", "duyuru_en"]
             + ["cila_menu_tr", "cila_menu_en", "cila_sehir_tr", "cila_sehir_en", "patlayici_test", "kosuvaril", "ipucu_en", "akis", "hedef24", "parcalanma", "bossdonma_k"])
    bomba, ad_dosya = True, "liste_07_12_cila.txt"
    baslik = ("# 07-08.12 cila turu KAPI (Fable): 07_12f son kapisinin 32'si + CilaOlcum (U1-U6, F1-F5, F3F4; Sehir U2) + patlayici / kosuvaril (U4 beklentisi) "
              "+ ipucu_en / akis / hedef24 / parcalanma / bossdonma_k (dokunulan sistemler)")
satirlar = [baslik]
for ad in ADLAR:
    satirlar.append("|".join(kaynak[ad]))
if bomba:
    for k in (4, 5):
        p = list(kaynak["bomba24"]); p[0] = f"bomba24_{k}"; p[4] = p[4].replace("\\bomba24.txt", f"\\bomba24_{k}.txt")
        satirlar.append("|".join(p))
# kip tam_tekrar: 08.12 tam kuyrukta tabana gore yeni cikan kararsiz adaylar 3'er kez (ana kosu + _t2 / _t3)
if kip == "tam_tekrar":
    TEKRAR = ["oyunici", "oyunici_en", "oyunici_en_uzun", "bomba24_5", "fener_en_uzun"]
    satir_ad = {s.split("|")[0]: s for s in satirlar[1:]}
    for ad in TEKRAR:
        for k in (2, 3):
            p = satir_ad[ad].split("|")
            p[0] = f"{ad}_t{k}"
            p[4] = p[4].replace(f"\\{ad}.txt", f"\\{ad}_t{k}.txt")
            satirlar.append("|".join(p))
    satirlar[0] += " + kararsiz adaylar 3'er tekrar"
    ad_dosya = "liste_08_12_cila_tekrar.txt"
hedef = os.path.join(kok, ad_dosya)
open(hedef, "w", encoding="utf-8", newline="\n").write("\n".join(satirlar) + "\n")
print(len(satirlar) - 1, "satir ->", hedef)
