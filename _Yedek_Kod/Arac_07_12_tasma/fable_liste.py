# 07.12 gece (Fable kosullari): yeni tarayici (KUCUK / KESIK, yonlu pencere) ile TR + EN bir tur ve uzun tus atamali (-uzunTus) tarama.
# liste_07_12_tasma_son.txt satirlarindan uretir. python fable_liste.py <cikti kok>   (ornek E:\ptz_out\tasma_07_12d)
import os, sys
kok = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_22_11_denetim"
cikti = sys.argv[1]
kaynak = {}
for s in open(os.path.join(kok, "liste_07_12_tasma_son.txt"), encoding="utf-8").read().splitlines():
    if s.strip() and not s.startswith("#"):
        kaynak[s.split("|")[0]] = s.split("|")

def yeni(ad, yeni_ad, uzun=False, dil=None):
    p = list(kaynak[ad])
    p[0] = yeni_ad
    ek = p[4].replace("E:\\ptz_out\\tasma_07_12c", cikti).replace(f"\\{ad}.txt", f"\\{yeni_ad}.txt")
    if dil:
        ek = ek.replace("-dil tr", "-dil " + dil)
    if uzun:
        ek += " -uzunTus"
    p[4] = ek
    return "|".join(p)

satirlar = ["# 07.12 gece Fable: KUCUK / KESIK + yonlu pencere suzgeci (TR + EN) ve -uzunTus (ORTA TIK, PAGEDOWN, SOL CTRL, FARE 4, SAG CTRL, INSERT)"]
for ad in ("tasma_tr", "tasma_en", "kalitekare_k", "kalitekare_s", "ipucu_tr", "ipucu_en", "akis", "akis_en", "akis_en_169", "akis_sehir_orta_169"):
    satirlar.append(yeni(ad, ad))
for ad in ("tasma_tr", "tasma_en", "hud", "hud_en", "ipucu_tr", "ipucu_en", "elektrik", "elektrik_en", "oyunici", "oyunici_en"):
    satirlar.append(yeni(ad, ad + "_uzun", uzun=True))
# en genis rozet (ORTA TIK -> MIDDLE CLICK) + EN "CHARGING 99%" (pil bitti) bir arada
satirlar.append(yeni("fener", "fener_en_uzun", uzun=True, dil="en"))
# bomba24 kararsiz ("halkadaki 4,8 m yaralandi" 01.12 / 02.12'de de): 3'ten 2'si temiz olmali
for k in (2, 3):
    satirlar.append(yeni("bomba24", f"bomba24_{k}"))
hedef = os.path.join(kok, "liste_07_12_fable.txt")
open(hedef, "w", encoding="utf-8", newline="\n").write("\n".join(satirlar) + "\n")
print(len(satirlar) - 1, "satir ->", hedef)

eski = ["# 07.12 gece Fable: 1920x1080 once / sonra, ESKI kodda (E:\\ptz_snap_eski) guncel TasmaTest"]
for ad in ("tasma_tr", "tasma_en"):
    # eski kodda dil eksigi yazilmasin (guncel dil_05_12_eksik dosyalarinin ustune yazardi)
    p = list(kaynak[ad]); p[0] = ad + "_eski"
    p[1] = r"Arac_07_12_tasma\TasmaTest.cs,Arac_07_12_tasma\TasmaYaz.cs"
    p[4] = f"-dil {ad[-2:]} -acilisGoster"
    eski.append("|".join(p))
hedef2 = os.path.join(kok, "liste_07_12_eski2.txt")
open(hedef2, "w", encoding="utf-8", newline="\n").write("\n".join(eski) + "\n")
print(hedef2)
