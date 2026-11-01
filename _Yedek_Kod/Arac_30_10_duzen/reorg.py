"""Dosya duzeni (30.10.2026): Assets/KarantinaSokagi ve Assets/SehirHaritasi icerigini kullanicinin klasor duzenine dagitir.
Hepsi .meta dosyalariyla birlikte TASINIR (GUID'ler degismez -> sahne / prefab / malzeme baglantilari bozulmaz).
Kullanim: python reorg.py <proje_koku> [--geri]    (--geri: ayni listeyi tersine uygular)
Her tasima 'tasima_gunlugu.txt'ye (proje kokunde degil, calistirma klasorunde) yazilir."""
import os, shutil, sys

kok = sys.argv[1]
geri = "--geri" in sys.argv
A = os.path.join(kok, "Assets")

# (eski, yeni) - Assets'e gore, klasor ya da dosya. SIRA ONEMLI (ust klasor once).
LISTE = [
    # --- Karantina Sokagi: sahne ---
    ("KarantinaSokagi/KarantinaSokagi.unity", "Scenes/KarantinaSokagi.unity"),
    ("KarantinaSokagi/KarantinaSokagi_Atmosfer.asset", "Scenes/KarantinaSokagi/KarantinaSokagi_Atmosfer.asset"),
    ("KarantinaSokagi/KarantinaSokagi_GeceAtmosfer.asset", "Scenes/KarantinaSokagi/KarantinaSokagi_GeceAtmosfer.asset"),
    ("KarantinaSokagi/KarantinaSokagi_NavMesh.asset", "Scenes/KarantinaSokagi/KarantinaSokagi_NavMesh.asset"),
    # --- Karantina Sokagi: tasarimlar (kullanicinin Material / Prefab / Audio klasorlerine) ---
    ("KarantinaSokagi/Dokular", "Material/Texture/Karantina"),
    ("KarantinaSokagi/Zemin", "Material/Texture/Karantina/Zemin"),
    ("KarantinaSokagi/Gokyuzu", "Material/Texture/Karantina/Gokyuzu"),
    ("KarantinaSokagi/Materyaller", "Material/Karantina"),
    ("KarantinaSokagi/Shader", "Material/Shader"),
    ("KarantinaSokagi/Modeller", "Prefab/Harita/Karantina"),
    ("KarantinaSokagi/Ses", "Audio/Karantina"),
    # --- scriptler (kullanicinin Script / Editor klasorlerine) ---
    ("KarantinaSokagi/Script", "Script/Harita"),
    ("KarantinaSokagi/Editor", "Editor/Harita"),
    # --- Sehir haritasi ---
    ("SehirHaritasi/Sehir_Atmosfer.asset", "Scenes/SampleScene/Sehir_Atmosfer.asset"),
    ("SehirHaritasi/Sehir_GeceAtmosfer.asset", "Scenes/SampleScene/Sehir_GeceAtmosfer.asset"),
    ("SehirHaritasi/Materyal", "Material/Sehir"),
    ("SehirHaritasi/Mesh", "Scenes/SampleScene/Mesh"),
]
# Tasima sonrasi bos kalan (icinde sadece .meta / bos klasor olan) eski kokler silinir.
BOS_KOKLER = ["KarantinaSokagi/Prefab", "KarantinaSokagi", "SehirHaritasi"]


def meta(yol):
    return yol + ".meta"


def tasi(eski, yeni):
    if not os.path.exists(eski):
        print("YOK (atlandi):", eski)
        return False
    if os.path.exists(yeni):
        raise SystemExit("HEDEF VAR, durduruldu: " + yeni)
    os.makedirs(os.path.dirname(yeni), exist_ok=True)
    shutil.move(eski, yeni)
    if os.path.exists(meta(eski)):
        shutil.move(meta(eski), meta(yeni))
    return True


log = []
if not geri:
    for e, y in LISTE:
        if tasi(os.path.join(A, e), os.path.join(A, y)):
            log.append("%s -> %s" % (e, y))
    for k in BOS_KOKLER:
        yol = os.path.join(A, k)
        if os.path.isdir(yol):
            kalan = [x for x in os.listdir(yol) if not x.endswith(".meta")]
            if kalan:
                print("BOS DEGIL, birakildi:", k, kalan[:5])
                continue
            shutil.rmtree(yol)
            if os.path.exists(meta(yol)):
                os.remove(meta(yol))
            log.append("silindi (bos): " + k)
else:
    for e, y in reversed(LISTE):
        if tasi(os.path.join(A, y), os.path.join(A, e)):
            log.append("%s -> %s" % (y, e))
open("tasima_gunlugu.txt", "w", encoding="utf-8").write("\n".join(log) + "\n")
print("\n".join(log))
