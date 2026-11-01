import sys
yol = sys.argv[1] + r"\Assets\Editor\Harita\SehirSahne.cs"
t = open(yol, encoding="utf-8").read()
eski = ("        EditorSceneManager.MarkSceneDirty(sahne);\n        EditorSceneManager.SaveScene(sahne);\n        AssetDatabase.SaveAssets();\n\n"
        "        // Sahne degisti: occlusion culling verisi")
yeni = ("        // NavMesh yenilendi: mermi / saglik / bomba noktalari haritaya yeniden esit dagitilir (yeni nesnelerin icine dusen nokta kalmasin).\n"
        "        KutuNoktalari.SahneyiDagit(sahne);\n        L(\"Kutu noktalari haritaya esit dagitildi (KutuNoktalari)\");\n\n" + eski)
assert t.count(eski) == 1, t.count(eski)
open(yol, "w", encoding="utf-8", newline="").write(t.replace(eski, yeni))
print("tamam")
