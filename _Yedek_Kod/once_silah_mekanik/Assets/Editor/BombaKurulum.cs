using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bomba atma kollari prefab'ini uretir: Pompali'nin kol modeli (male01Mesh) silahsiz + sag elde bomba modeli + BombaKollari.
// Menu: Oyun > Bomba > Kollari kur  (Assets/Resources/BombaKollari.prefab, tekrar calistirilabilir).
public static class BombaKurulum
{
    const string Kaynak = "Assets/Prefab/Weapons/Pompalı.prefab";
    const string Hedef = "Assets/Resources/BombaKollari.prefab";
    const string BombaModeli = "Assets/Prefab/Other/granate - Copy.prefab";
    const string PozSahnesi = "Assets/Scenes/SampleScene.unity";
    const string MalzemeYolu = "Assets/Resources/BombaYorunge.mat";
    // Eldeki bombanin gercek boyu (metre, uzun ekseni).
    public const float BombaBoyu = 0.105f;

    [MenuItem("Oyun/Bomba/Kollari kur")]
    public static void KollariKur()
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(Kaynak);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "BombaKollari";
        go.SetActive(true);   // kaynak prefab'in koku pasif kaydedilmis
        OyundakiPozuKopyala(go);

        // silah modeli, kovan noktalari ve silah betikleri gider; sadece kol iskeleti + kol modeli kalir
        foreach (Transform c in go.transform.Cast<Transform>().ToArray())
            if (c.name != "Game_engine" && c.GetComponent<SkinnedMeshRenderer>() == null) Object.DestroyImmediate(c.gameObject);
        foreach (var mb in go.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(mb);
        Object.DestroyImmediate(go.GetComponent<Animator>());
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;   // kemikler kodla tasiniyor; sinir kutusu eski kalip kirpilmasin
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Transform Bul(string ad) => go.GetComponentsInChildren<Transform>(true).First(t => t.name == ad);
        var kollar = go.AddComponent<BombaKollari>();
        kollar.sag = new BombaKollari.Kol { ustKol = Bul("upperarm_r"), altKol = Bul("lowerarm_r"), altKolUc = Bul("lowerarm_r_end"), bilek = Bul("lowerarm_r.001") };
        kollar.sol = new BombaKollari.Kol { ustKol = Bul("upperarm_l"), altKol = Bul("lowerarm_l"), altKolUc = Bul("lowerarm_l_end"), bilek = Bul("lowerarm_l.001") };

        // bomba: sag elin kavradigi yerin ortasina (parmak eklemlerinin ortalamasi), uzun ekseni isaret parmagi ->
        // serce parmak yonunde (tabanca kabzasi gibi); boyu gercek el bombasi kadar.
        Transform el = Bul("hand_r");
        var parmaklar = el.GetComponentsInChildren<Transform>(true).Where(t => t != el && !t.name.Contains("thumb") && !t.name.EndsWith("_end")).ToArray();
        Vector3 merkez = parmaklar.Aggregate(Vector3.zero, (s, t) => s + t.position) / parmaklar.Length;
        Vector3 eksen = (Bul("index_01_r").position - Bul("pinky_01_r").position).normalized;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(BombaModeli);
        Mesh mesh = model.GetComponent<MeshFilter>().sharedMesh;
        Vector3 ext = mesh.bounds.size;
        int uzun = ext.x >= ext.y && ext.x >= ext.z ? 0 : (ext.y >= ext.z ? 1 : 2);
        Vector3 uzunEksen = uzun == 0 ? Vector3.right : (uzun == 1 ? Vector3.up : Vector3.forward);

        var bomba = new GameObject("ElBombasi");
        bomba.transform.SetParent(el, false);
        bomba.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = bomba.AddComponent<MeshRenderer>();
        mr.sharedMaterials = model.GetComponent<MeshRenderer>().sharedMaterials;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        float olcek = BombaBoyu / ext[uzun];
        bomba.transform.rotation = Quaternion.FromToRotation(uzunEksen, eksen);
        bomba.transform.localScale = Vector3.one * olcek / el.lossyScale.x;
        // model pivotu sinir kutusunun ortasinda olmayabilir: kutunun merkezi kavrama merkezine gelsin
        bomba.transform.position = merkez - bomba.transform.TransformVector(mesh.bounds.center);
        kollar.eldekiBomba = bomba.transform;
        kollar.yorungeMalzemesi = YorungeMalzemesi();

        go.transform.localPosition = kaynak.transform.localPosition;
        System.IO.Directory.CreateDirectory("Assets/Resources");
        PrefabUtility.SaveAsPrefabAsset(go, Hedef);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        Debug.Log($"BombaKurulum: {Hedef} kuruldu (bomba olcegi {olcek:F4}, uzun eksen {uzun}, parmak {parmaklar.Length}).");
        SesleriBagla();
    }

    // Yorunge cizgisi / hedef halkalari: isiksiz, saydam, renk LineRenderer'dan (Sprites/Default her build'de var).
    static Material YorungeMalzemesi()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MalzemeYolu);
        if (m == null)
        {
            m = new Material(Shader.Find("Sprites/Default")) { name = "BombaYorunge" };
            AssetDatabase.CreateAsset(m, MalzemeYolu);
        }
        return m;
    }

    // Yeni bomba sesleri (Assets/Audio/Uretilen, _Yedek_Kod\Arac_30_10\bomba_ses.py) Resources/SesKutuphanesi'ne.
    static void SesleriBagla()
    {
        var kutuphane = Resources.Load<SesKutuphanesi>("SesKutuphanesi");
        if (kutuphane == null) { Debug.LogWarning("BombaKurulum: Resources/SesKutuphanesi yok"); return; }
        AudioClip Ses(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Uretilen/" + ad + ".wav");
        kutuphane.bombaPim = Ses("bomba_pim");
        kutuphane.bombaFirlatma = Ses("bomba_firlat");
        kutuphane.bombaSekme = new[] { Ses("bomba_sekme_1"), Ses("bomba_sekme_2"), Ses("bomba_sekme_3") }.Where(k => k != null).ToArray();
        EditorUtility.SetDirty(kutuphane);
        AssetDatabase.SaveAssets();
        Debug.Log($"BombaKurulum: sesler baglandi (pim {kutuphane.bombaPim != null}, firlatma {kutuphane.bombaFirlatma != null}, sekme {kutuphane.bombaSekme.Length})");
    }

    // Prefab'daki kemikler bind pozunda (parmaklar acik). Oyundaki Pompali'nin kemikleri (sahnedeki ornek) kavrama
    // pozunda: kol + parmak yerel donusleri oradan alinir. IK bu pozu dinlenme sayar, bomba da bu avuca oturur.
    static void OyundakiPozuKopyala(GameObject go)
    {
        Scene? acilan = null;
        var gm = Object.FindObjectsOfType<GameManager>(true).FirstOrDefault(g => g.Weapons != null && g.Weapons.Length > 1);
        if (gm == null)
        {
            var s = EditorSceneManager.OpenScene(PozSahnesi, OpenSceneMode.Additive);
            acilan = s;
            gm = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GameManager>(true)).FirstOrDefault();
        }
        Transform silah = gm != null ? gm.Weapons[1].transform : null;
        int adet = 0;
        if (silah != null)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                var k = silah.Find(AnimationUtility.CalculateTransformPath(t, go.transform));
                if (k == null) continue;
                t.localPosition = k.localPosition;
                t.localRotation = k.localRotation;
                t.localScale = k.localScale;
                adet++;
            }
        }
        else Debug.LogWarning("BombaKurulum: sahnede Pompali bulunamadi, parmaklar bind pozunda kalacak");
        if (acilan.HasValue) EditorSceneManager.CloseScene(acilan.Value, true);
        Debug.Log($"BombaKurulum: oyundaki pozdan {adet} kemik kopyalandi");
    }

    public static void KurBatch()
    {
        KollariKur();
        EditorApplication.Exit(0);
    }
}
