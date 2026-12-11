# -*- coding: utf-8 -*-
# 05.12: dil test kuyrugu. Ingilizce testler (-dil en + eksik ceviri dokumu) + 01.12 tam listesi Turkce (-dil tr) -> Arac_22_11_denetim\liste_05_12_dil.txt
import os
B = os.path.dirname(os.path.abspath(__file__))
D = os.path.join(B, "..", "Arac_22_11_denetim")
EKSIK = r"E:\ptz_out\dil_05_12_eksik"
EK = r"Arac_05_12_dil\DilEksikYaz.cs"
EN = [
    ("dil", r"Arac_05_12_dil\DilTest.cs", "DilTest.Run", "-dtOut", "", 30),
    ("ayar_en", r"Arac_17_11_ayar_onizleme\AyarTest.cs", "AyarTest.Run", "-atOut", "", 30),
    ("menugorunum_en", r"Arac_16_11_menu\MenuGorunumTest.cs", "MenuGorunumTest.Run", "-mgOut", "", 20),
    ("giris_k_en", r"Arac_17_11_giris\GirisGorunumTest.cs", "GirisGorunumTest.Run", "-ggOut", "-ggSahne Assets/Scenes/KarantinaSokagi.unity -ggZorluk 1 -ggKural 0", 20),
    ("giris_s_en", r"Arac_17_11_giris\GirisGorunumTest.cs", "GirisGorunumTest.Run", "-ggOut", "-ggSahne Assets/Scenes/SampleScene.unity -ggZorluk 3 -ggKural 0", 20),
    ("hud_en", r"Arac_13_11_elektrik\HudTest.cs", "HudTest.Run", "-htOut", "", 20),
    ("akis_en", r"Arac_17_11_oyun_ici\AkisTest.cs", "AkisTest.Run", "-akOut", "", 40),
    ("akis_sehir_en", r"Arac_22_11_denetim\AkisSehirTest.cs", "AkisSehirTest.Run", "-akOut", "-akZorluk 1", 45),
    ("uidurum_k_en", r"Arac_17_11_ses_ui\UiDurumTest.cs", "UiDurumTest.Run", "-udOut", "", 25),
    ("acilis9_tam_en", r"Arac_24_11_acilis9\AcilisTest9.cs", "AcilisTest9.Run", "-atOut", "-atMod tam -atBoyut 1920x1080 -acilisGoster", 20),
    ("marka_tam_en", r"Arac_18_11_marka\MarkaTest.cs", "MarkaTest.Run", "-atOut", "-atMod tam -markaGoster -acilisGoster", 20),
    ("sonmermi_k_en", r"Arac_18_11_sonmermi\SonMermiTest.cs", "SonMermiTest.Run", "-smOut", "-smMod tam -smSilah Ak47 -smHedef kafa -smSahne KarantinaSokagi -smZombi copzombie_l_actisdato -smNamluOlcu 0 -smYuz on -sonMermiGoster", 20),
    ("bossdonma_k_en", r"Arac_18_11_boss_donma\BossDonmaTest.cs", "BossDonmaTest.Run", "-bdOut", "-bdSahne Assets/Scenes/KarantinaSokagi.unity", 25),
    ("rutbe_en", r"Arac_25_11_rutbe\RutbeTest.cs", "RutbeTest.Run", "-rtOut", "", 25),
    ("kartbalta_en", r"Arac_25_11_kart_balta\KartBaltaTest.cs", "KartBaltaTest.Run", "-kbOut", "", 25),
    ("serit_en", r"Arac_16_11_menu\SilahSeridiTest.cs", "SilahSeridiTest.Run", "-ssOut", "", 20),
    ("kafaavi_en", r"Arac_16_11_menu\KafaAviTest.cs", "KafaAviTest.Run", "-kaOut", "", 20),
    ("hedef24_en", r"Arac_24_11_bomba_hedef\HedefTest24.cs", "HedefTest24.Run", "-h4Out", "", 25),
    ("oyunici_en", r"Arac_17_11_oyun_ici\OyunIciTest.cs", "OyunIciTest.Run", "-oiOut", "", 25),
    ("elektrik_en", r"Arac_13_11_elektrik\ElektrikTest.cs", "ElektrikTest.Run", "-etOut", "", 20),
    ("incele25_en", r"Arac_24_11_inceleme2\InceleTest25.cs", "InceleTest25.Run", "-i5Out", "", 25),
    ("ortam_en", r"Arac_25_11_denetim_atmosfer\OrtamTest.cs", "OrtamTest.Run", "-otOut", "", 30),
]
sat = ["# 05.12 dil: once Ingilizce testler (-dil en, eksik ceviri " + EKSIK + "), sonra 01.12 tam listesi Turkce (-dil tr)"]
for ad, dos, met, out, ek, dk in EN:
    dosyalar = dos if ad == "dil" else dos + "," + EK
    # DilTest dili kendisi degistirir (Turkceden baslar)
    ekler = "" if ad == "dil" else (ek + " " if ek else "") + "-dil en -dilEksikOut " + os.path.join(EKSIK, ad + ".txt")
    sat.append("|".join([ad, dosyalar, met, out, ekler, str(dk)]))
for s in open(os.path.join(D, "liste_01_12_son.txt"), encoding="utf-8").read().splitlines():
    if not s.strip() or s.startswith("#"): continue
    p = s.split("|")
    p[4] = (p[4] + " " if p[4].strip() else "") + "-dil tr"
    sat.append("|".join(p))
open(os.path.join(D, "liste_05_12_dil.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(sat) + "\n")
print(len(sat) - 1, "test")
