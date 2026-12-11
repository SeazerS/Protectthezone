import os, sys
kok = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_22_11_denetim"
kaynak = os.path.join(kok, "liste_07_12_son2.txt")
YAZ = r"Arac_07_12_tasma\TasmaYaz.cs"
TEST = r"Arac_07_12_tasma\TasmaTest.cs"
cikti_kok = sys.argv[1] if len(sys.argv) > 1 else r"E:\ptz_out\tasma_07_12"

satirlar = ["# 07.12 gece: yazi tasmasi taramasi (Arac_07_12_tasma). TasmaTest matrisi + 46'lik regresyonun her testinde TasmaYaz (-tasmaOut)"]
satirlar.append(f"tasma_en|{TEST},{YAZ},Arac_05_12_dil\\DilEksikYaz.cs|TasmaTest.Run|-tsOut|-dil en -acilisGoster -dilEksikOut E:\\ptz_out\\dil_05_12_eksik\\tasma_en.txt|45")
satirlar.append(f"tasma_tr|{TEST},{YAZ}|TasmaTest.Run|-tsOut|-dil tr -acilisGoster|45")
for s in open(kaynak, encoding="utf-8").read().splitlines():
    if not s.strip() or s.startswith("#"):
        continue
    p = s.split("|")
    ad = p[0].strip()
    dosyalar = p[1].strip()
    p[1] = YAZ if dosyalar == "-" else dosyalar + "," + YAZ
    ek = p[4].strip()
    p[4] = (ek + " " if ek else "") + f"-tasmaOut {cikti_kok}\\yazi\\{ad}.txt"
    satirlar.append("|".join(p))
    # HUD gercek 16:9'da da (batch ekrani 4:3): iki akis daha, tuvaller 1920x1080 dokuya bagli
    if ad in ("akis_en", "akis_sehir_orta"):
        q = list(p)
        q[0] = ad + "_169"
        q[4] = q[4].replace(f"\\yazi\\{ad}.txt", f"\\yazi\\{ad}_169.txt").replace(f"\\{ad}.txt", f"\\{ad}_169.txt") + " -tasmaOran 1920x1080"
        satirlar.append("|".join(q))
    # kararsizlar (fener 6 -> 6, ortam Sehir isildak 0 kare arada bir): son turda 3'er kez
    if ad in ("fener", "ortam_en") and len(sys.argv) > 2:
        for k in (2, 3):
            q = list(p)
            q[0] = f"{ad}_{k}"
            q[4] = q[4].replace(f"\\{ad}.txt", f"\\{ad}_{k}.txt")
            satirlar.append("|".join(q))
hedef = os.path.join(kok, sys.argv[2] if len(sys.argv) > 2 else "liste_07_12_tasma.txt")
open(hedef, "w", encoding="utf-8", newline="\n").write("\n".join(satirlar) + "\n")
print(len(satirlar) - 1, "satir ->", hedef)

eski = ["# 07.12 gece: tarayici dogrulamasi ESKI kodda (E:\\ptz_snap_eski: rutbe karti sigdirmasiz, HOLD THE ZONE)",
        f"tasma_en_eski|{TEST},{YAZ}|TasmaTest.Run|-tsOut|-dil en -acilisGoster|45"]
hedef2 = os.path.join(kok, "liste_07_12_tasma_eski.txt")
open(hedef2, "w", encoding="utf-8", newline="\n").write("\n".join(eski) + "\n")
print(hedef2)
