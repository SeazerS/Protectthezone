using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): zombi ayak tabani - zemin olcumu (giriste ve oyunda)
// -gzOut <klasor> -gzSahne <yol> -gzMod giris|oyun [-gzYan "t1,t2"] [-gzAna "t1,t2"] [-gzSure sn] [-gzTur Pumpkinhulk|hepsi]
// [-gzFootIK kontrolcu1,kontrolcu2|hepsi] [-gzPencere sn] [-gzYakin m]
public static class GirisZeminTest
{
    static string cikti, sahne, mod, tur;
    static int kare;
    static float sure = 22f, t0 = -1f;
    static List<float> yanAnlar = new List<float>(), anaAnlar = new List<float>();
    static StreamWriter csv;
    static readonly StringBuilder sb = new StringBuilder();
    static RenderTexture rt;
    static Texture2D tex;
    static Camera yanKam;
    static Light lamba;
    const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;

    class Iz
    {
        public string ad;
        public GameObject go;
        public Animator an;
        public ZeminOturtma zo;
        public SkinnedMeshRenderer[] smr;
        public Mesh[] bake;
        public bool[] olcekli;
        // her renderer icin kose -> 0 sol ayak, 1 sag ayak, -1 diger
        public sbyte[][] taraf;
        public Transform[] ayak = new Transform[2], parmak = new Transform[2];
        public Transform kalca;
        public readonly Dictionary<string, List<float>> durumAyak = new Dictionary<string, List<float>>();
        public readonly List<float> basanHata = new List<float>();
        public string ilkOlcu;
        public readonly Dictionary<string, int> isabet = new Dictionary<string, int>();
    }
    static readonly List<Iz> izler = new List<Iz>();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static float F(string s) => float.Parse(s, C);
    static List<float> Liste(string s) => s == null ? new List<float>() : s.Split(',').Where(x => x.Trim() != "").Select(x => F(x.Trim())).ToList();
    static string S(float f) => f.ToString("F3", C);

    public static void Run()
    {
        cikti = Arg("-gzOut") ?? "X:/zemin";
        sahne = Arg("-gzSahne") ?? "Assets/Scenes/SampleScene.unity";
        mod = Arg("-gzMod") ?? "giris";
        tur = Arg("-gzTur") ?? "Pumpkinhulk";
        if (Arg("-gzSure") != null) sure = F(Arg("-gzSure"));
        yanAnlar = Liste(Arg("-gzYan"));
        anaAnlar = Liste(Arg("-gzAna"));
        Directory.CreateDirectory(cikti);
        if (mod == "oyun") typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        else GirisSahnesi.Sifirla();
        string ik = Arg("-gzFootIK");
        if (ik != null)
        {
            var yollar = ik == "hepsi"
                ? AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/Animasyon" }).Select(AssetDatabase.GUIDToAssetPath).ToArray()
                : ik.Split(',').Select(a => AssetDatabase.FindAssets(a + " t:AnimatorController").Select(AssetDatabase.GUIDToAssetPath).First()).ToArray();
            foreach (var yol in yollar)
            {
                var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(yol);
                if (ac == null) continue;
                foreach (var l in ac.layers) foreach (var s in l.stateMachine.states) if (!s.state.name.Contains("Death") && !s.state.name.Contains("Dying")) s.state.iKOnFeet = true;
                sb.AppendLine("footIK " + yol);
            }
        }
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        csv = new StreamWriter(Path.Combine(cikti, "kayit.csv"));
        csv.WriteLine("ad;t;durum;norm;kokY;kokZemin;kaldirma;solTaban;solAcik;solCarp;sagTaban;sagAcik;sagCarp;zoSolZemin;zoSagZemin;tahSol;tahSag;x;z");
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) sb.AppendLine("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static bool Istenen(string ad) => tur == "hepsi" || tur.Split(',').Any(t => ad.StartsWith(t));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                rt = new RenderTexture(1280, 720, 24);
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                yanKam = new GameObject("GzKamera").AddComponent<Camera>();
                yanKam.enabled = false;
                yanKam.nearClipPlane = 0.05f;
                lamba = new GameObject("GzLamba").AddComponent<Light>();
                lamba.type = LightType.Point;
                lamba.range = 14f;
                lamba.intensity = 0f;
                lamba.shadows = LightShadows.None;
                return;
            }
            float t;
            if (mod == "giris")
            {
                var g = GirisSahnesi.Aktif;
                if (g == null) { if (kare > 90 || izler.Count > 0) { Ozet(); Bitir(0); } return; }
                if (izler.Count == 0)
                {
                    for (int i = 0; i < 40; i++)
                    {
                        var a = g.AktorAl(i);
                        if (a != null && Istenen(a.name)) izler.Add(Kur(a.gameObject, a.name + "#" + i));
                    }
                    if (izler.Count == 0) { sb.AppendLine("aktor yok"); Bitir(2); return; }
                }
                t = g.Zaman;
                if (t > 19.15f) { Ozet(); Bitir(0); return; }
            }
            else
            {
                if (kare < 40) return;
                if (kare == 40) { Dogur(); t0 = Time.time; return; }
                t = Time.time - t0;
                // savunma dusmesin: oyun bitince zaman duruyor
                GameManager.Instance.HealtBar.fillAmount = 1f;
                if (t > sure || Time.timeScale == 0f) { sb.AppendLine("bitis t=" + t + " timeScale=" + Time.timeScale); Ozet(); Bitir(0); return; }
            }
            foreach (var iz in izler) if (iz.go != null) Olc(iz, t);
            if (yanAnlar.Count > 0 && t >= yanAnlar[0]) { foreach (var iz in izler) if (iz.go != null) Yandan(iz, "yan_" + iz.ad.Split(' ')[0] + "_" + t.ToString("00.0", C)); yanAnlar.RemoveAt(0); }
            if (anaAnlar.Count > 0 && t >= anaAnlar[0]) { Ana("ana_" + t.ToString("00.0", C)); anaAnlar.RemoveAt(0); }
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); Bitir(3); }
    }

    static void Dogur()
    {
        var gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        var prefablar = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" }).Select(x => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(x)))
            .Where(p => p.GetComponent<Dusman>() != null && Istenen(p.name)).ToList();
        int h = Arg("-gzHedef") != null ? int.Parse(Arg("-gzHedef")) : 0;
        Vector3 hedef = gm.EnemyAttackPoint[h].transform.position;
        Vector3 bas = gm.EnemySpawnPoint[0].transform.position;
        var yol = GirisSahnesi.Yol(bas, hedef);
        float yakin = Arg("-gzYakin") != null ? F(Arg("-gzYakin")) : -1f;
        for (int i = 0; i < prefablar.Count; i++)
        {
            Vector3 p = bas;
            if (yakin > 0f)
            {
                // yolun sonundan geriye (yakin + i*3.5) m
                float kalan = yakin + i * 3.5f;
                for (int j = yol.Length - 1; j > 0; j--)
                {
                    float u = Vector3.Distance(yol[j], yol[j - 1]);
                    if (kalan <= u) { p = Vector3.Lerp(yol[j], yol[j - 1], kalan / u); break; }
                    kalan -= u;
                    p = yol[j - 1];
                }
            }
            else p = bas + new Vector3((i - prefablar.Count * 0.5f) * 2.5f, 0f, 0f);
            if (NavMesh.SamplePosition(p, out NavMeshHit nh, 6f, NavMesh.AllAreas)) p = nh.position;
            var go = Object.Instantiate(prefablar[i], p, Quaternion.LookRotation(Vector3.ProjectOnPlane(hedef - p, Vector3.up)));
            go.GetComponent<Dusman>().DusmanBelirtec(gm.EnemyAttackPoint[h]);
            izler.Add(Kur(go, prefablar[i].name));
            sb.AppendLine($"dogdu {prefablar[i].name} {p} hedef {hedef}");
        }
    }

    static Iz Kur(GameObject go, string ad)
    {
        var z = new Iz { ad = ad, go = go, an = go.GetComponentInChildren<Animator>(), zo = go.GetComponent<ZeminOturtma>() };
        if (z.zo == null) z.zo = go.AddComponent<ZeminOturtma>();
        if (Arg("-gzPencere") != null) z.zo.pencere = F(Arg("-gzPencere"));
        z.an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        z.smr = go.GetComponentsInChildren<SkinnedMeshRenderer>();
        z.bake = z.smr.Select(_ => new Mesh()).ToArray();
        z.olcekli = new bool[z.smr.Length];
        z.taraf = new sbyte[z.smr.Length][];
        bool insan = z.an.isHuman;
        Transform B(HumanBodyBones b, string yedek) => insan ? z.an.GetBoneTransform(b) : go.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == yedek);
        z.ayak[0] = B(HumanBodyBones.LeftFoot, "Foot.L");
        z.ayak[1] = B(HumanBodyBones.RightFoot, "Foot.R");
        if (insan) { z.parmak[0] = z.an.GetBoneTransform(HumanBodyBones.LeftToes); z.parmak[1] = z.an.GetBoneTransform(HumanBodyBones.RightToes); }
        z.kalca = B(HumanBodyBones.Hips, "Hips");
        for (int i = 0; i < z.smr.Length; i++)
        {
            var r = z.smr[i];
            r.BakeMesh(z.bake[i]);
            z.bake[i].RecalculateBounds();
            var tr = r.transform;
            Vector3 hedef = r.bounds.size;
            float fa = (Sinir(z.bake[i].bounds, tr.localToWorldMatrix).size - hedef).sqrMagnitude;
            float fb = (Sinir(z.bake[i].bounds, Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one)).size - hedef).sqrMagnitude;
            z.olcekli[i] = fa <= fb;
            // ayak kemiklerine (ve altindakilere) bagli koseler
            var kemik = r.bones;
            var taraf = new sbyte[kemik.Length];
            for (int k = 0; k < kemik.Length; k++)
            {
                taraf[k] = -1;
                for (int s = 0; s < 2; s++) if (kemik[k] != null && z.ayak[s] != null && kemik[k].IsChildOf(z.ayak[s])) taraf[k] = (sbyte)s;
            }
            var ag = r.sharedMesh;
            var bw = ag != null && ag.isReadable ? ag.boneWeights : new BoneWeight[0];
            z.taraf[i] = new sbyte[bw.Length];
            for (int v = 0; v < bw.Length; v++)
                z.taraf[i][v] = bw[v].boneIndex0 < taraf.Length && bw[v].weight0 >= 0.4f ? taraf[bw[v].boneIndex0] : (sbyte)-1;
        }
        return z;
    }

    static Bounds Sinir(Bounds b, Matrix4x4 m)
    {
        var s = new Bounds(m.MultiplyPoint3x4(b.min), Vector3.zero);
        for (int i = 0; i < 8; i++)
            s.Encapsulate(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z)));
        return s;
    }

    // zombilerin kendi carpistiricilari haric, en ustteki yuzey
    static float Zemin(Vector3 p, float yukari, out string ad)
    {
        ad = "-";
        var v = Physics.RaycastAll(new Vector3(p.x, p.y + yukari, p.z), Vector3.down, yukari + 4f, ~0, QueryTriggerInteraction.Ignore);
        float y = float.NaN, en = float.MaxValue;
        foreach (var h in v)
        {
            if (h.collider.GetComponentInParent<Dusman>() != null || h.collider.GetComponentInParent<GirisAktor>() != null) continue;
            if (h.distance < en) { en = h.distance; y = h.point.y; ad = h.collider.name; }
        }
        return y;
    }

    // ZeminOturtma'nin yaptigi gibi: kalca + 0.6'dan asagi, CharacterController haric en yakin
    static float ZoZemin(Iz iz, Vector3 p)
    {
        float ustY = Mathf.Max(iz.kalca.position.y, iz.go.transform.position.y) + 0.6f;
        Vector3 bas = new Vector3(p.x, Mathf.Max(ustY, p.y + 0.6f), p.z);
        var v = Physics.RaycastAll(bas, Vector3.down, bas.y - p.y + 2.5f, ~0, QueryTriggerInteraction.Ignore);
        float y = float.NaN, en = float.MaxValue;
        foreach (var h in v)
        {
            if (h.collider is CharacterController) continue;
            if (h.distance < en) { en = h.distance; y = h.point.y; }
        }
        if (float.IsNaN(y) && NavMesh.SamplePosition(p, out NavMeshHit ag, 2f, NavMesh.AllAreas)) y = ag.position.y;
        return y;
    }

    static readonly List<Vector3> nok = new List<Vector3>();

    static void Olc(Iz iz, float t)
    {
        Vector3[] taban = { Vector3.positiveInfinity, Vector3.positiveInfinity };
        for (int i = 0; i < iz.smr.Length; i++)
        {
            if (!iz.smr[i].enabled || !iz.smr[i].gameObject.activeInHierarchy) continue;
            iz.smr[i].BakeMesh(iz.bake[i]);
            iz.bake[i].GetVertices(nok);
            var tr = iz.smr[i].transform;
            Matrix4x4 m = iz.olcekli[i] ? tr.localToWorldMatrix : Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
            var tf = iz.taraf[i];
            for (int v = 0; v < nok.Count && v < tf.Length; v++)
            {
                int k = tf[v];
                if (k < 0) continue;
                Vector3 w = m.MultiplyPoint3x4(nok[v]);
                if (w.y < taban[k].y) taban[k] = w;
            }
        }
        string[] carp = new string[2];
        float[] acik = new float[2], zoZem = new float[2], tahmin = new float[2];
        float bilek = (float)typeof(ZeminOturtma).GetField("bilekYuksekligi", Ozel).GetValue(iz.zo);
        float parmakY = (float)typeof(ZeminOturtma).GetField("parmakYuksekligi", Ozel).GetValue(iz.zo);
        if (iz.ilkOlcu == null && bilek > 0f) iz.ilkOlcu = $"bilek {S(bilek)} parmak {S(parmakY)}";
        for (int k = 0; k < 2; k++)
        {
            if (float.IsInfinity(taban[k].y)) { acik[k] = float.NaN; carp[k] = "?"; }
            else { float z = Zemin(taban[k], 1.0f, out carp[k]); acik[k] = taban[k].y - z; }
            zoZem[k] = ZoZemin(iz, iz.ayak[k].position);
            float tah = iz.ayak[k].position.y - bilek;
            if (iz.parmak[k] != null) tah = Mathf.Min(tah, iz.parmak[k].position.y - parmakY);
            tahmin[k] = tah - taban[k].y;
        }
        Vector3 kok = iz.go.transform.position;
        float kokZ = Zemin(kok, 1.0f, out _);
        float kaldirma = (float)typeof(ZeminOturtma).GetField("kaldirma", Ozel).GetValue(iz.zo);
        var st = iz.an.GetCurrentAnimatorStateInfo(0);
        string durum = new[] { "Walk", "Run", "Saldiri", "Saldiri2", "Scream", "Death", "Idle", "Attack", "Dying" }.FirstOrDefault(s => st.IsName(s)) ?? st.shortNameHash.ToString();
        if (iz.an.IsInTransition(0)) durum += ">";
        csv.WriteLine(string.Join(";", new[] { iz.ad, S(t), durum, S(st.normalizedTime), S(kok.y), S(kokZ), S(kaldirma),
            S(taban[0].y), S(acik[0]), carp[0], S(taban[1].y), S(acik[1]), carp[1], S(zoZem[0]), S(zoZem[1]), S(tahmin[0]), S(tahmin[1]), S(kok.x), S(kok.z) }));
        string anahtar = durum.TrimEnd('>');
        if (!iz.durumAyak.TryGetValue(anahtar, out var l)) iz.durumAyak[anahtar] = l = new List<float>();
        float a0 = float.IsNaN(acik[0]) ? 99f : acik[0], a1 = float.IsNaN(acik[1]) ? 99f : acik[1];
        float enAlt = Mathf.Min(a0, a1);
        if (enAlt < 98f) l.Add(enAlt);
        // basan ayak (zemine 5 cm'den yakin): ZeminOturtma'nin taban tahmini ne kadar sapiyor
        int b = a0 <= a1 ? 0 : 1;
        if (enAlt < 0.05f && enAlt > -0.05f) iz.basanHata.Add(tahmin[b]);
        for (int k = 0; k < 2; k++) { string c = carp[k]; iz.isabet[c] = (iz.isabet.TryGetValue(c, out int n) ? n : 0) + 1; }
    }

    static string Q(List<float> l, float q) { if (l.Count == 0) return "-"; var s = l.OrderBy(x => x).ToList(); return S(s[Mathf.Clamp(Mathf.RoundToInt(q * (s.Count - 1)), 0, s.Count - 1)]); }

    static void Ozet()
    {
        sb.AppendLine("EN ALTTAKI AYAK TABANI - ZEMIN (m): min / %10 / med / %90 / max (n)   |  basan ayakta ZeminOturtma tahmin hatasi med");
        foreach (var iz in izler)
        {
            float bilek = iz.zo != null ? (float)typeof(ZeminOturtma).GetField("bilekYuksekligi", Ozel).GetValue(iz.zo) : -1f;
            float parmakY = iz.zo != null ? (float)typeof(ZeminOturtma).GetField("parmakYuksekligi", Ozel).GetValue(iz.zo) : -1f;
            sb.AppendLine($"{iz.ad}   basan-tahmin-hatasi med {Q(iz.basanHata, 0.5f)} (n {iz.basanHata.Count})  bilek {S(bilek)} parmak {S(parmakY)}");
            foreach (var kv in iz.durumAyak)
                sb.AppendLine($"     {kv.Key,-10} {Q(kv.Value, 0)} / {Q(kv.Value, 0.1f)} / {Q(kv.Value, 0.5f)} / {Q(kv.Value, 0.9f)} / {Q(kv.Value, 1f)}  ({kv.Value.Count})");
        }
    }

    static void Cek(Camera c, string ad)
    {
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static void Yandan(Iz iz, string ad)
    {
        float olcek = Mathf.Abs(iz.go.transform.lossyScale.y);
        Vector3 orta = (iz.ayak[0].position + iz.ayak[1].position) * 0.5f;
        Vector3 yan = iz.go.transform.right;
        float enIyi = -1f;
        foreach (var y in new[] { iz.go.transform.right, -iz.go.transform.right, iz.go.transform.forward, -iz.go.transform.forward })
        {
            float bos = Physics.Raycast(orta + Vector3.up * 0.3f, y, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 7f;
            if (bos > enIyi) { enIyi = bos; yan = y; }
        }
        float mesafe = Mathf.Min(2.4f * Mathf.Max(1f, olcek * 0.9f), enIyi - 0.3f);
        float zemin = Zemin(orta, 1f, out _);
        Vector3 kp = orta + yan * mesafe;
        kp.y = (float.IsNaN(zemin) ? orta.y : zemin) + 0.25f;
        Vector3 bak = new Vector3(orta.x, kp.y + 0.15f * olcek, orta.z);
        yanKam.transform.SetPositionAndRotation(kp, Quaternion.LookRotation(bak - kp));
        yanKam.fieldOfView = 40f;
        lamba.transform.position = kp + Vector3.up * 1.5f;
        lamba.intensity = 6f;
        // digerleri gorunmesin
        var gizli = new List<Renderer>();
        foreach (var o in izler) if (o != iz && o.go != null) foreach (var r in o.go.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; gizli.Add(r); }
        Cek(yanKam, ad);
        foreach (var r in gizli) r.enabled = true;
        lamba.intensity = 0f;
    }

    static void Ana(string ad)
    {
        var cam = Camera.main;
        var g = GirisSahnesi.Aktif;
        Canvas tuval = g != null ? g.ArayuzTuvali : null;
        if (tuval != null)
        {
            tuval.renderMode = RenderMode.ScreenSpaceCamera;
            tuval.worldCamera = cam;
            tuval.planeDistance = 0.5f;
            Canvas.ForceUpdateCanvases();
        }
        Cek(cam, ad);
        if (tuval != null) tuval.renderMode = RenderMode.ScreenSpaceOverlay;
    }

    static void Bitir(int kod)
    {
        csv?.Flush(); csv?.Close();
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
