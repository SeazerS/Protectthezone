# 08.12 fener A/B: ayni yukte simdiki kaynak (A) ile 07-12_gece yayin kaynagi (B) yan yana; A sonra parcalanma / cila_sehir_en tekrari
# python ab_liste.py <cikti kok> [fener adedi]
import os, sys
kok = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_22_11_denetim"
cikti = sys.argv[1]
n = int(sys.argv[2]) if len(sys.argv) > 2 else 6
FE = r"Arac_19_11_fener\FenerTest.cs,Arac_07_12_tasma\TasmaYaz.cs|FenerTest.Run|-feOut"
PT = r"Arac_09_11_bitirme\ParcalanmaTest.cs,Arac_07_12_tasma\TasmaYaz.cs|ParcalanmaTest.Run|-ptOut"
CO = r"Arac_07_12_cila\CilaOlcum.cs|CilaOlcum.Sehir|-coOut"


def fener(ad, taraf):
    return f"{ad}|{FE}|-dil en -tasmaOut {cikti}\\{taraf}\\yazi\\{ad}.txt -uzunTus|25"


a = ["# 08.12 A: simdiki kaynak, fener_en_uzun x" + str(n) + " + parcalanma / cila_sehir_en tekrar"]
a += [fener(f"fener_a{i}", "a") for i in range(1, n + 1)]
a += [f"parcalanma_t{k}|{PT}|-dil tr -tasmaOut {cikti}\\a\\yazi\\parcalanma_t{k}.txt|30" for k in (2, 3)]
a += [f"cila_sehir_en_t{k}|{CO}|-dil en|15" for k in (2, 3)]
b = ["# 08.12 B: 07-12_gece yayin kaynagi (E:\\ptz_snap_yayin), fener_en_uzun x" + str(n)]
b += [fener(f"fener_b{i}", "b") for i in range(1, n + 1)]
for ad, s in (("liste_08_12_ab_a.txt", a), ("liste_08_12_ab_b.txt", b)):
    open(os.path.join(kok, ad), "w", encoding="utf-8", newline="\n").write("\n".join(s) + "\n")
    print(len(s) - 1, "satir ->", ad)
