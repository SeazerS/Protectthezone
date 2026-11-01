"""Dosya duzeni sonrasi kod / veri dosyalarindaki eski yol metinlerini yeni yollarla degistirir. Her degisiklik beklenen adetle
dogrulanir (adet tutmazsa durur). Kullanim: python yol_duzelt.py <proje_koku>"""
import os, re, sys

kok = sys.argv[1]
A = os.path.join(kok, "Assets")
hatalar = []


def oku(rel):
    with open(os.path.join(A, rel), encoding="utf-8") as f:
        return f.read()


def yaz(rel, metin):
    with open(os.path.join(A, rel), "w", encoding="utf-8", newline="") as f:
        f.write(metin)


def degistir(rel, eski, yeni, adet=1):
    m = oku(rel)
    n = m.count(eski)
    if n != adet:
        hatalar.append("%s: '%s' beklenen %d, bulunan %d" % (rel, eski[:70], adet, n))
        return
    yaz(rel, m.replace(eski, yeni))


# BOM kontrolu: dosyalar UTF-8 BOM'lu olabilir; open(encoding=utf-8) BOM'u metne katar, yazarken korunur (ayni karakter).
H = "Editor/Harita/"

# ---------- KarantinaKurulum
degistir(H + "KarantinaKurulum.cs",
    '    public const string Kok = "Assets/KarantinaSokagi";\n    const string KurulumJson = Kok + "/Editor/kurulum.json";\n    public const string MatKlasor = Kok + "/Materyaller";',
    '    // Karantina Sokagi varliklari kullanicinin klasor duzenine dagitildi (30.10.2026); eski Assets/KarantinaSokagi/<altklasor> karsiliklari:\n'
    '    public const string KurulumJson = "Assets/Editor/Harita/kurulum.json";                 // eski Editor/kurulum.json\n'
    '    public const string ModelKlasor = "Assets/Prefab/Harita/Karantina";                    // eski Modeller (FBX + Uretilen mesh)\n'
    '    public const string MatKlasor = "Assets/Material/Karantina";                           // eski Materyaller\n'
    '    public const string DokuKlasor = "Assets/Material/Texture/Karantina";                  // eski Dokular\n'
    '    public const string ZeminKlasor = DokuKlasor + "/Zemin";                               // eski Zemin\n'
    '    public const string GokyuzuKlasor = DokuKlasor + "/Gokyuzu";                           // eski Gokyuzu\n'
    '    public const string SesKlasor = "Assets/Audio/Karantina";                              // eski Ses\n'
    '    public const string SahneKlasor = "Assets/Scenes/KarantinaSokagi";                     // sahnenin atmosfer / NavMesh varliklari\n'
    '    public const string SahneYolu = "Assets/Scenes/KarantinaSokagi.unity";                 // eski KarantinaSokagi.unity')

# ---------- KarantinaSahne
S = H + "KarantinaSahne.cs"
degistir(S, '    public const string Kok = KarantinaKurulum.Kok;\n    public const string SahneYolu = Kok + "/KarantinaSokagi.unity";',
            '    public const string SahneYolu = KarantinaKurulum.SahneYolu;')
degistir(S, 'const string UretilenMat = Kok + "/Materyaller/Uretilen";', 'const string UretilenMat = KarantinaKurulum.MatKlasor + "/Uretilen";')
degistir(S, 'const string UretilenDoku = Kok + "/Dokular/Uretilen";', 'const string UretilenDoku = KarantinaKurulum.DokuKlasor + "/Uretilen";')
degistir(S, 'string dYol = Kok + "/Gokyuzu/" + hdri', 'string dYol = KarantinaKurulum.GokyuzuKlasor + "/" + hdri')
degistir(S, 'string yol = Kok + "/Materyaller/Uretilen/Karantina_Duzlem.asset";', 'string yol = KarantinaKurulum.MatKlasor + "/Uretilen/Karantina_Duzlem.asset";')
degistir(S, 'Kok + "/Prefab/Mermiler_Sabit.prefab"', 'KarantinaKurulum.ModelKlasor + "/Mermiler_Sabit.prefab"', 2)
degistir(S, 'LoadAssetAtPath<AudioClip>(Kok + "/Ses/" + ad + ".wav")', 'LoadAssetAtPath<AudioClip>(KarantinaKurulum.SesKlasor + "/" + ad + ".wav")')
degistir(S, 'new[] { Kok + "/Ses" }', 'new[] { KarantinaKurulum.SesKlasor }')
degistir(S, 'string pYol = Kok + "/KarantinaSokagi_Atmosfer.asset";', 'string pYol = KarantinaKurulum.SahneKlasor + "/KarantinaSokagi_Atmosfer.asset";')
degistir(S, 'string gYol = Kok + "/KarantinaSokagi_GeceAtmosfer.asset";', 'string gYol = KarantinaKurulum.SahneKlasor + "/KarantinaSokagi_GeceAtmosfer.asset";')
degistir(S, 'string yol = Kok + "/KarantinaSokagi_NavMesh.asset";', 'string yol = KarantinaKurulum.SahneKlasor + "/KarantinaSokagi_NavMesh.asset";')

# ---------- KarantinaCephe / KarantinaAtmosfer
degistir(H + "KarantinaCephe.cs", 'Kok + "/Modeller/" + ad + "/" + ad + ".fbx"', 'KarantinaKurulum.ModelKlasor + "/" + ad + "/" + ad + ".fbx"')
m = oku(H + "KarantinaAtmosfer.cs")
n = m.count('Kok + "/Modeller/Uretilen')
if n != 7:
    hatalar.append("KarantinaAtmosfer: Kok + \"/Modeller/Uretilen beklenen 7, bulunan %d" % n)
else:
    yaz(H + "KarantinaAtmosfer.cs", m.replace('Kok + "/Modeller/Uretilen', 'KarantinaKurulum.ModelKlasor + "/Uretilen'))

# ---------- KarantinaIceAktarma (AssetPostprocessor)
I = H + "KarantinaIceAktarma.cs"
degistir(I, '    const string Kok = "Assets/KarantinaSokagi/";',
            '    // Karantina dokulari Assets/Material/Texture/Karantina, modelleri Assets/Prefab/Harita/Karantina altinda (30.10.2026 duzeni).\n'
            '    const string DokuKok = KarantinaKurulum.DokuKlasor + "/";\n    const string ModelKok = KarantinaKurulum.ModelKlasor + "/";')
degistir(I, 'if (!assetPath.StartsWith(Kok) || !assetImporter.importSettingsMissing) return;\n        var ti', 'if (!assetPath.StartsWith(DokuKok) || !assetImporter.importSettingsMissing) return;\n        var ti')
degistir(I, 'bool zemin = assetPath.StartsWith(Kok + "Zemin/");', 'bool zemin = assetPath.StartsWith(KarantinaKurulum.ZeminKlasor + "/");')
degistir(I, 'if (!assetPath.StartsWith(Kok) || !assetImporter.importSettingsMissing) return;\n        var mi', 'if (!assetPath.StartsWith(ModelKok) || !assetImporter.importSettingsMissing) return;\n        var mi')
degistir(I, '// Assets/KarantinaSokagi altindaki dokularin ve modellerin ice aktarma ayarlari.', '// Karantina Sokagi dokularinin ve modellerinin ice aktarma ayarlari.')

# ---------- KarantinaSes (yorum)
degistir(H + "KarantinaSes.cs", 'Klipler Assets/KarantinaSokagi/Ses', 'Klipler Assets/Audio/Karantina')

# ---------- SehirSahne
Z = H + "SehirSahne.cs"
degistir(Z, '    const string SehirKlasor = "Assets/SehirHaritasi";',
            '    // Sehir haritasinin urettigi varliklar (30.10.2026 duzeni): malzemeler Material/Sehir, mesh + atmosfer profilleri Scenes/SampleScene.\n'
            '    const string SehirMatKlasor = "Assets/Material/Sehir";\n    const string SehirSahneKlasor = "Assets/Scenes/SampleScene";\n    const string SehirMeshKlasor = SehirSahneKlasor + "/Mesh";')
degistir(Z, '        KarantinaKurulum.Klasor(SehirKlasor);\n        KarantinaKurulum.Klasor(SehirKlasor + "/Materyal");\n        KarantinaKurulum.Klasor(SehirKlasor + "/Mesh");',
            '        KarantinaKurulum.Klasor(SehirMatKlasor);\n        KarantinaKurulum.Klasor(SehirMeshKlasor);')
degistir(Z, 'LoadAssetAtPath<Mesh>(Kok + "/Materyaller/Uretilen/Karantina_Duzlem.asset")', 'LoadAssetAtPath<Mesh>(KarantinaKurulum.MatKlasor + "/Uretilen/Karantina_Duzlem.asset")')
degistir(Z, 'LoadAssetAtPath<Mesh>(Kok + "/Modeller/Uretilen/KumTorbasi.asset")', 'LoadAssetAtPath<Mesh>(KarantinaKurulum.ModelKlasor + "/Uretilen/KumTorbasi.asset")')
degistir(Z, 'string yol = SehirKlasor + "/Materyal/Sehir_Zemin.mat";', 'string yol = SehirMatKlasor + "/Sehir_Zemin.mat";')
degistir(Z, 'string yol = SehirKlasor + "/Mesh/" + ad + ".asset";', 'string yol = SehirMeshKlasor + "/" + ad + ".asset";')
degistir(Z, '!p.StartsWith(SehirKlasor));', '!p.StartsWith(SehirMatKlasor));')
degistir(Z, 'string yol = SehirKlasor + "/Materyal/" + m.name', 'string yol = SehirMatKlasor + "/" + m.name')
degistir(Z, 'string pYol = SehirKlasor + "/Sehir_Atmosfer.asset";', 'string pYol = SehirSahneKlasor + "/Sehir_Atmosfer.asset";')
degistir(Z, 'string gYol = SehirKlasor + "/Sehir_GeceAtmosfer.asset";', 'string gYol = SehirSahneKlasor + "/Sehir_GeceAtmosfer.asset";')

# ---------- diger editor araclari (sahne / ses yollari)
degistir("Editor/OyunMenuKurulumu.cs", '"Assets/KarantinaSokagi/KarantinaSokagi.unity"', '"Assets/Scenes/KarantinaSokagi.unity"')
degistir("Editor/OyunMenuKurulumu.cs", '"Assets/KarantinaSokagi/Ses/ruzgar_gece.wav"', '"Assets/Audio/Karantina/ruzgar_gece.wav"')
degistir("Editor/OyunBakimKurulumu.cs", '"Assets/KarantinaSokagi/Ses"', '"Assets/Audio/Karantina"')
degistir("Editor/KaydiriciOnarim.cs", '"Assets/KarantinaSokagi/KarantinaSokagi.unity"', '"Assets/Scenes/KarantinaSokagi.unity"')
degistir("Editor/DengeKurulum.cs", '"Assets/KarantinaSokagi/KarantinaSokagi.unity"', '"Assets/Scenes/KarantinaSokagi.unity"')

# ---------- kurulum.json
J = H + "kurulum.json"
m = oku(J)
oncesi = m.count("Assets/KarantinaSokagi/")
m = m.replace("Assets/KarantinaSokagi/Modeller/", "Assets/Prefab/Harita/Karantina/")
m = m.replace("Assets/KarantinaSokagi/Dokular/", "Assets/Material/Texture/Karantina/")
m = m.replace("Assets/KarantinaSokagi/Zemin/", "Assets/Material/Texture/Karantina/Zemin/")
m = m.replace("Assets/KarantinaSokagi/Gokyuzu/", "Assets/Material/Texture/Karantina/Gokyuzu/")
if "Assets/KarantinaSokagi" in m:
    hatalar.append("kurulum.json: eski yol kaldi: " + m[m.index("Assets/KarantinaSokagi"):][:100])
else:
    yaz(J, m)
print("kurulum.json: %d eski yol degistirildi" % oncesi)

# ---------- ProjectSettings/EditorBuildSettings.asset
ebs = os.path.join(kok, "ProjectSettings", "EditorBuildSettings.asset")
m = open(ebs, encoding="utf-8").read()
if "Assets/KarantinaSokagi/KarantinaSokagi.unity" in m:
    m = m.replace("Assets/KarantinaSokagi/KarantinaSokagi.unity", "Assets/Scenes/KarantinaSokagi.unity")
    open(ebs, "w", encoding="utf-8", newline="").write(m)
    print("EditorBuildSettings guncellendi")
else:
    hatalar.append("EditorBuildSettings: eski sahne yolu yok")

if hatalar:
    print("HATALAR:")
    print("\n".join(hatalar))
    sys.exit(1)
print("tamam")
