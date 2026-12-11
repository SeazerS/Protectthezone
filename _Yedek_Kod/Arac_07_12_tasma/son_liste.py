# 07.12 gece son tur: kuyruk listesi uretir.
# python son_liste.py <cikti kok> [kip]
#   kip son3 (varsayilan): Fable M1 + KEYPADMULTIPLY + oyun sonu ozeti -> liste_07_12_son3.txt
#   kip once: B1 / B2 / B3a ONCESI isaret olcusu (anlik kopyada eski kod) -> liste_07_12_once.txt
#   kip son4: SON KAPI (B1 / B2 / B3a sonrasi): son3'un 24'u + varsayilan tusla HUD / elektrik + kenar supurme TR / EN -> liste_07_12_son4.txt
import os, sys
kok = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_22_11_denetim"
cikti = sys.argv[1]
kip = sys.argv[2] if len(sys.argv) > 2 else "son3"
kaynak = {}
for ad, eski in (("liste_07_12_tasma_son.txt", r"E:\ptz_out\tasma_07_12c"), ("liste_07_12_fable.txt", r"E:\ptz_out\tasma_07_12d")):
    for s in open(os.path.join(kok, ad), encoding="utf-8").read().splitlines():
        if s.strip() and not s.startswith("#"):
            p = s.split("|")
            p[4] = p[4].replace(eski, cikti)
            kaynak[p[0]] = p

# kenar supurme (Fable B2 / B3a kapisi): iki harita, 0-360 x egim -20 / 0 / +20
KS = r"Arac_07_12_tasma\KenarSupurmeTest.cs"
kaynak["kenar_tr"] = ["kenar_tr", KS, "KenarSupurmeTest.Run", "-ksOut", "-dil tr", "25"]
kaynak["kenar_en"] = ["kenar_en", KS + r",Arac_05_12_dil\DilEksikYaz.cs", "KenarSupurmeTest.Run", "-ksOut",
                      r"-dil en -dilEksikOut E:\ptz_out\dil_05_12_eksik\kenar_en.txt", "25"]
# Fable B1 kapisi: gorev karti tablosunun sag ucu <= +410 (16:9, 16:10, 5:4; iki harita)
DT = r"Arac_07_12_tasma\DuyuruTabloOlc.cs"
kaynak["duyuru_tr"] = ["duyuru_tr", DT, "DuyuruTabloOlc.Run", "-dtOut", "-dil tr", "15"]
kaynak["duyuru_en"] = ["duyuru_en", DT, "DuyuruTabloOlc.Run", "-dtOut", "-dil en", "15"]

# akis_en ilk (en uzun) sirada: oyun sonu paneli (BitisPaneli iki satir + bant) tam akista
SON3 = ["akis_en", "tasma_tr", "tasma_en", "tasma_tr_uzun", "tasma_en_uzun", "hud_uzun", "hud_en_uzun", "elektrik_uzun", "elektrik_en_uzun",
        "ipucu_tr_uzun", "ipucu_en_uzun", "oyunici", "oyunici_en", "oyunici_uzun", "oyunici_en_uzun", "sonmermi_k_en", "uidurum_k",
        "fener_en_uzun", "menu", "ayar_en", "dil", "alarmtus"]
if kip == "once":
    ADLAR, bomba, ad_dosya = ["kenar_tr", "hud_uzun", "hud_en_uzun", "elektrik_uzun", "elektrik_en_uzun", "oyunici_uzun", "oyunici_en_uzun"], False, "liste_07_12_once.txt"
    baslik = "# 07.12 gece Fable B1 / B2 / B3a ONCESI: ISARET_EKRAN / ISARET_BINME olcusu + kenar supurme eski kodda (anlik kopyada yalniz araclar yeni)"
elif kip == "son4":
    # kenar supurme ve uzun akis basta: en uzun suren testler once dagitilsin
    ADLAR, bomba, ad_dosya = ["kenar_tr", "kenar_en"] + SON3 + ["hud", "hud_en", "elektrik", "elektrik_en", "duyuru_tr", "duyuru_en"], True, "liste_07_12_son4.txt"
    baslik = ("# 07.12 gece SON KAPI: Fable B1 (Yanki tablosu 820) + B2 (savunma isaretleri kenarda aralanir) + B3a (kutu yazisi ekrana kayar) "
              "+ M1 / N1 / tus cipi; 24 test + varsayilan tusla HUD / elektrik + kenar supurme TR / EN")
else:
    ADLAR, bomba, ad_dosya = SON3, True, "liste_07_12_son3.txt"
    baslik = ("# 07.12 gece son tur: Fable M1 (ayarlar tus dugmesi 104 -> 128) + -uzunTus KEYPADMULTIPLY + oyun sonu ozeti iki satir "
              "(ortadaki ayiracta kirilir, bant uzar); bomba24 kararsizligi 2 tekrar")
satirlar = [baslik]
for ad in ADLAR:
    satirlar.append("|".join(kaynak[ad]))
if bomba:
    for k in (4, 5):
        p = list(kaynak["bomba24"]); p[0] = f"bomba24_{k}"; p[4] = p[4].replace("\\bomba24.txt", f"\\bomba24_{k}.txt")
        satirlar.append("|".join(p))
hedef = os.path.join(kok, ad_dosya)
open(hedef, "w", encoding="utf-8", newline="\n").write("\n".join(satirlar) + "\n")
print(len(satirlar) - 1, "satir ->", hedef)
