using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 10.12 (kullanıcı: "ceset olan haritada bazı zombiler zemine oturmamış, havada asılı"): ölüm klibi yarı düşmüş bir pozda bitiyor (gövde
// bir noktadan değiyor, bacaklar 10-34 cm havada), eski yerleştirme bu pozu olduğu gibi koyuyordu. Cesetler yeniden pişirilir: gövde
// yerçekimiyle yatar (ağırlık merkezi en alçak duruş), havada kalan uzuv eklemlerinden yere iner (dirsek / diz yalnız kendi yönüne
// bükülür), batan uzuv kalkar; yer ve yön aynı, kan gölleri izler
public static class CesetYatir
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    const int Katman = 31;
    const float Temas = 0.003f, AdimDerece = 1.5f, KokSiniri = 40f, BukumEnCok = 140f;
    public static readonly List<string> Gunluk = new List<string>();
    static void L(string s) { Gunluk.Add(s); Debug.Log("[CesetYatir] " + s); }

    [MenuItem("Oyun/Karantina Sokagi/Cesetleri zemine yatir")]
    public static void Menu()
    {
        Calistir();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    public static void Calistir()
    {
        Gunluk.Clear();
        ilkNormal.Clear();
        var cesetler = Object.FindObjectsOfType<Transform>(true).Where(t => t.name.StartsWith("Ceset_") && t.parent != null && t.parent.name == "Cesetler").OrderBy(t => t.name).ToList();
        foreach (var c in cesetler)
        {
            if (!int.TryParse(c.name.Substring(6), out int i) || i < 1 || i > KarantinaSahne.CesetPrefablari.Length) { L("UYARI: " + c.name + " listede yok"); continue; }
            Yatir(c, KarantinaSahne.CesetPrefablari[i - 1]);
        }
        AssetDatabase.SaveAssets();
    }

    enum Parca { Govde, SolKol, SagKol, SolBacak, SagBacak }

    class Deri { public SkinnedMeshRenderer smr; public Parca[] parca; public Mesh m; }

    class Uzuv { public Parca p; public Transform kok, orta, uc; public float kokToplam; public Vector3 ilk; }

    static void Yatir(Transform kok, string prefabAdi)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/" + prefabAdi + ".prefab");
        if (pf == null) { L("UYARI: ceset prefabi yok " + prefabAdi); return; }
        var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var mb in z.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var ajan = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (ajan != null) ajan.enabled = false;
        var an = z.GetComponent<Animator>();
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.applyRootMotion = true;
        an.Rebind();
        an.Play("Death", 0, 0f);
        an.Update(0f);
        float sure = an.GetCurrentAnimatorStateInfo(0).length;
        const float adim = 1f / 60f;
        for (float t = 0f; t < sure - 0.0001f; t += adim) an.Update(Mathf.Min(adim, sure - t));
        // animatör artık kemiklere yazmasın (eklem düzeltmeleri kalsın)
        an.enabled = false;

        // eski pişirmedeki gibi izdüşüm ortası kökte; ceset aynı yerde, yalnız yatay yönüyle
        var smrs = z.GetComponentsInChildren<SkinnedMeshRenderer>();
        Bounds b0 = smrs[0].bounds;
        foreach (var s in smrs) b0.Encapsulate(s.bounds);
        var tasiyici = new GameObject("_ceset_tasiyici").transform;
        z.transform.SetParent(tasiyici, true);
        z.transform.position -= new Vector3(b0.center.x, 0f, b0.center.z);
        Vector3 ileri = Vector3.ProjectOnPlane(kok.rotation * Vector3.forward, Vector3.up);
        Quaternion yaw = ileri.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(ileri.normalized, Vector3.up) : Quaternion.identity;
        Vector3 eskiOrta = kok.position;
        tasiyici.SetPositionAndRotation(new Vector3(kok.position.x, kok.position.y + 0.3f, kok.position.z), yaw);

        var zemin = ZeminKur(kok, tasiyici.position);
        zeminRef = -999f;
        float zr = ZeminY(new Vector3(kok.position.x, kok.position.y + 0.5f, kok.position.z));
        zeminRef = float.IsNaN(zr) ? kok.position.y : zr;
        var deri = DeriHazirla(an);
        var uzuvlar = new[]
        {
            new Uzuv { p = Parca.SolBacak, kok = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), orta = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), uc = an.GetBoneTransform(HumanBodyBones.LeftFoot) },
            new Uzuv { p = Parca.SagBacak, kok = an.GetBoneTransform(HumanBodyBones.RightUpperLeg), orta = an.GetBoneTransform(HumanBodyBones.RightLowerLeg), uc = an.GetBoneTransform(HumanBodyBones.RightFoot) },
            new Uzuv { p = Parca.SolKol, kok = an.GetBoneTransform(HumanBodyBones.LeftUpperArm), orta = an.GetBoneTransform(HumanBodyBones.LeftLowerArm), uc = an.GetBoneTransform(HumanBodyBones.LeftHand) },
            new Uzuv { p = Parca.SagKol, kok = an.GetBoneTransform(HumanBodyBones.RightUpperArm), orta = an.GetBoneTransform(HumanBodyBones.RightLowerArm), uc = an.GetBoneTransform(HumanBodyBones.RightHand) },
        }.Where(u => u.kok != null && u.orta != null && u.uc != null).ToArray();

        L(string.Format(C, "{0} ({1}) once: {2}", kok.name, prefabAdi, Ozet(Olc(deri))));
        // 1) katı gövde gibi yatar: ağırlık merkezini en alçağa indiren eğim (+-24 derece, kaba sonra ince)
        Yerlestir(tasiyici, deri);
        L(string.Format(C, "{0} yatti: {1}", kok.name, Ozet(Olc(deri))));
        // 2) gövde ağırlığıyla iner, havada kalan uzuv iner, batan kalkar; dört tur (kök eklem toplam en çok 40 derece, dirsek / diz 0-140)
        foreach (var u in uzuvlar) u.ilk = Vector3.Cross(u.orta.position - u.kok.position, u.uc.position - u.orta.position);
        void Turlar(int adet)
        {
            for (int tur = 0; tur < adet; tur++)
            {
                float gt = Olc(deri).enAz[(int)Parca.Govde];
                tasiyici.position -= Vector3.up * (gt - Temas);
                foreach (var u in uzuvlar) UzuvOturt(u, deri);
            }
        }
        Turlar(3);
        // ölüm pozu belde kavisli bitiyor: omurga / göğüs / boyun en çok 20'şer derece gevşer, gövdenin alt yüzü yere yaklaşır
        GovdeGevset(an, deri, tasiyici);
        Turlar(2);
        // 3) son kez yere değsin; kalan batma 2 cm'yi geçmesin
        Indir(tasiyici, deri);
        var son = Olc(deri, 1);
        float kalanBatma = -son.enAz.Min();
        // son kesim bütün köşelerle: kapı 2 cm, burada 1.5 cm
        if (kalanBatma > 0.015f) { tasiyici.position += Vector3.up * (kalanBatma - 0.015f); son = Olc(deri, 1); }
        L(string.Format(C, "{0} sonra: {1}", kok.name, Ozet(son)));

        // pişir: eski parçalar silinir, yeni örgüler aynı adlarla
        for (int k = kok.childCount - 1; k >= 0; k--) Object.DestroyImmediate(kok.GetChild(k).gameObject);
        Bounds yb = smrs[0].bounds;
        foreach (var s in smrs) yb.Encapsulate(s.bounds);
        kok.SetPositionAndRotation(new Vector3(yb.center.x, tasiyici.position.y, yb.center.z), Quaternion.identity);
        kok.localScale = Vector3.one;
        KarantinaKurulum.Klasor(KarantinaKurulum.ModelKlasor + "/Uretilen");
        int sira = 0;
        foreach (var s in smrs)
        {
            var m = new Mesh { name = kok.name + "_" + s.name };
            s.BakeMesh(m, false);
            m.RecalculateBounds();
            string yol = KarantinaKurulum.ModelKlasor + "/Uretilen/" + kok.name + "_" + (sira++) + ".asset";
            AssetDatabase.DeleteAsset(yol);
            AssetDatabase.CreateAsset(m, yol);
            var g = new GameObject(s.name);
            g.transform.SetParent(kok, false);
            g.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
            g.transform.localScale = s.transform.lossyScale;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
        // kan gölü / sıçraması cesedin izdüşüm ortasıyla kayar, zemine yeniden oturur
        Vector3 kay = new Vector3(yb.center.x - eskiOrta.x, 0f, yb.center.z - eskiOrta.z);
        int kan = 0;
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
        {
            if (!(t.name == "Kan_Golu" || t.name == "Kan_Sicrama")) continue;
            if (new Vector2(t.position.x - eskiOrta.x, t.position.z - eskiOrta.z).magnitude > 1.6f) continue;
            float pay = t.position.y - ZeminY(t.position);
            Vector3 yeni = t.position + kay;
            float zy = ZeminY(yeni);
            if (!float.IsNaN(zy) && !float.IsNaN(pay)) yeni.y = zy + Mathf.Clamp(pay, 0.01f, 0.02f);
            t.position = yeni;
            kan++;
        }
        L(string.Format(C, "{0}: izdusum ortasi {1:F2} m kaydi, kan izi {2} tasindi", kok.name, kay.magnitude, kan));
        Object.DestroyImmediate(tasiyici.gameObject);
        foreach (var c in zemin) if (c != null) Object.DestroyImmediate(c.gameObject);
        foreach (var d in deri) Object.DestroyImmediate(d.m);
    }

    // ağırlık merkezi en alçakta kalacak eğim; her denemede ceset en alçak noktasıyla zemine iner
    static void Yerlestir(Transform tasiyici, List<Deri> deri)
    {
        var (v, _) = Noktalar(deri);
        Vector3 c = Vector3.zero;
        foreach (var p in v) c += p;
        c /= v.Count;
        float enIyi = float.MaxValue; Vector2 iyi = Vector2.zero;
        void Dene(float ax, float az)
        {
            var q = Quaternion.Euler(ax, 0f, az);
            float dus = float.MaxValue;
            foreach (var p in v)
            {
                Vector3 w = c + q * (p - c);
                float g = ZeminY(w);
                if (!float.IsNaN(g)) dus = Mathf.Min(dus, w.y - g);
            }
            if (dus == float.MaxValue) return;
            float h = c.y - dus;
            if (h < enIyi - 1e-5f) { enIyi = h; iyi = new Vector2(ax, az); }
        }
        for (float ax = -24f; ax <= 24.01f; ax += 4f) for (float az = -24f; az <= 24.01f; az += 4f) Dene(ax, az);
        Vector2 kaba = iyi;
        for (float ax = kaba.x - 4f; ax <= kaba.x + 4.01f; ax += 1f) for (float az = kaba.y - 4f; az <= kaba.y + 4.01f; az += 1f) Dene(ax, az);
        var qq = Quaternion.Euler(iyi.x, 0f, iyi.y);
        tasiyici.SetPositionAndRotation(c + qq * (tasiyici.position - c), qq * tasiyici.rotation);
        L(string.Format(C, "   egim ({0:F0}, {1:F0}) derece", iyi.x, iyi.y));
        Indir(tasiyici, deri);
    }

    const float OmurgaSiniri = 20f;
    static void GovdeGevset(Animator an, List<Deri> deri, Transform tasiyici)
    {
        var eklemler = new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck }
            .Select(an.GetBoneTransform).Where(t => t != null).ToArray();
        // gövdenin uzun ekseni (kalçadan boyuna) ve ona dik yatay eksen
        Transform kalca = an.GetBoneTransform(HumanBodyBones.Hips), boyun = an.GetBoneTransform(HumanBodyBones.Neck) ?? an.GetBoneTransform(HumanBodyBones.Head);
        if (kalca == null || boyun == null) return;
        Vector3 uzun = Vector3.ProjectOnPlane(boyun.position - kalca.position, Vector3.up);
        if (uzun.sqrMagnitude < 1e-6f) uzun = tasiyici.forward;
        uzun.Normalize();
        Vector3 yan = Vector3.Cross(Vector3.up, uzun).normalized;
        var toplam = new Dictionary<(Transform, int), float>();
        float simdi = Olc(deri).govdeAlt15;
        for (int n = 0; n < 60; n++)
        {
            bool iyilesti = false;
            foreach (var e in eklemler)
                for (int ek = 0; ek < 2; ek++)
                {
                    Vector3 eksen = ek == 0 ? yan : uzun;
                    toplam.TryGetValue((e, ek), out float tp);
                    Quaternion q0 = e.rotation;
                    float iyi = simdi; float iyiA = 0f;
                    foreach (float a in new[] { AdimDerece, -AdimDerece })
                    {
                        if (Mathf.Abs(tp + a) > OmurgaSiniri) continue;
                        e.rotation = Quaternion.AngleAxis(a, eksen) * q0;
                        float gt = Olc(deri).enAz[(int)Parca.Govde];
                        tasiyici.position -= Vector3.up * (gt - Temas);
                        float d = Olc(deri).govdeAlt15;
                        tasiyici.position += Vector3.up * (gt - Temas);
                        if (d < iyi - 0.0005f) { iyi = d; iyiA = a; }
                    }
                    e.rotation = Quaternion.AngleAxis(iyiA, eksen) * q0;
                    if (iyiA != 0f) { toplam[(e, ek)] = tp + iyiA; simdi = iyi; iyilesti = true; }
                }
            if (!iyilesti) break;
        }
        L(string.Format(C, "   omurga gevsedi: {0}", string.Join(" ", toplam.Where(kv => kv.Value != 0f).Select(kv => kv.Key.Item1.name + (kv.Key.Item2 == 0 ? "/egim " : "/yan ") + kv.Value.ToString("F1", C)))));
    }

    static void Indir(Transform tasiyici, List<Deri> deri)
    {
        float enAz = Olc(deri).enAz.Min();
        tasiyici.position -= Vector3.up * (enAz - Temas);
    }

    // uzuv yere değene kadar iner (ya da batıyorsa kalkar); önce kök eklem, sonra orta eklem
    static void UzuvOturt(Uzuv u, List<Deri> deri)
    {
        ilkNormal[u.orta] = u.ilk;
        for (int n = 0; n < 120; n++)
        {
            var o = Olc(deri);
            float g = o.enAz[(int)u.p];
            bool batik = g < -Temas;
            if (!batik && g <= 0.01f) break;
            bool iyilesti = false;
            // kök eklem (omuz / kalça): uzvun alçak ucu yatay eksende aşağı / yukarı
            if (u.kokToplam < KokSiniri && EklemAdimi(u, u.kok, deri, g, false)) { u.kokToplam += AdimDerece; iyilesti = true; }
            else if (EklemAdimi(u, u.orta, deri, g, true)) iyilesti = true;
            if (!iyilesti) break;
        }
    }

    // bir adım: iki yönü dener, uzvun yere uzaklığını 0'a yaklaştıran ve hiçbir yeri batırmayan yön kalır
    static bool EklemAdimi(Uzuv u, Transform e, List<Deri> deri, float g0, bool mentese)
    {
        Vector3 r = (e == u.kok ? u.uc.position : u.uc.position) - e.position;
        Vector3 eksen = mentese ? MenteseEkseni(u) : Vector3.Cross(r, Vector3.up);
        if (eksen.sqrMagnitude < 1e-8f) return false;
        eksen.Normalize();
        Quaternion q0 = e.rotation;
        float iyi = g0 < -Temas ? -g0 : Mathf.Max(0f, g0 - Temas); float iyiA = 0f;
        foreach (float a in new[] { AdimDerece, -AdimDerece })
        {
            e.rotation = Quaternion.AngleAxis(a, eksen) * q0;
            if (mentese && !BukumUygun(u)) continue;
            var o = Olc(deri);
            if (o.enAz[(int)Parca.Govde] < -Temas) continue;
            float g = o.enAz[(int)u.p];
            float d = g < -Temas ? -g : Mathf.Max(0f, g - Temas);
            if (d < iyi - 1e-4f) { iyi = d; iyiA = a; }
        }
        e.rotation = Quaternion.AngleAxis(iyiA, eksen) * q0;
        return iyiA != 0f;
    }

    static Vector3 MenteseEkseni(Uzuv u)
    {
        Vector3 a = u.orta.position - u.kok.position, b = u.uc.position - u.orta.position;
        Vector3 n = Vector3.Cross(a, b);
        return n.sqrMagnitude > 1e-6f ? n : u.orta.right;
    }

    // dirsek / diz: kemikler arası büküm 0-140 derece ve bükülme kendi yönünde (ters bükülmez)
    static readonly Dictionary<Transform, Vector3> ilkNormal = new Dictionary<Transform, Vector3>();
    static bool BukumUygun(Uzuv u)
    {
        Vector3 a = u.orta.position - u.kok.position, b = u.uc.position - u.orta.position;
        float bukum = Vector3.Angle(a, b);
        if (bukum > BukumEnCok) return false;
        Vector3 n = Vector3.Cross(a, b);
        if (!ilkNormal.TryGetValue(u.orta, out var n0)) { ilkNormal[u.orta] = n; return true; }
        return bukum < 3f || Vector3.Dot(n, n0) > 0f;
    }

    // cesedin çevresindeki görünen örgüler geçici çarpıştırıcı alır (ceset ve kan izleri hariç)
    static List<Collider> ZeminKur(Transform kok, Vector3 merkez)
    {
        var l = new List<Collider>();
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.name.StartsWith("Kan_") || r.transform.IsChildOf(kok)) continue;
            bool ceset = false;
            for (var a = r.transform; a != null; a = a.parent) if (a.name == "Cesetler") { ceset = true; break; }
            if (ceset) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds b = r.bounds;
            if (new Vector2(b.center.x - merkez.x, b.center.z - merkez.z).magnitude > 3f + 0.5f * new Vector2(b.size.x, b.size.z).magnitude) continue;
            var go = new GameObject("_zemin_" + r.name) { layer = Katman };
            go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            go.transform.localScale = r.transform.lossyScale;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            l.Add(mc);
        }
        Physics.SyncTransforms();
        return l;
    }

    // köşe başına parça: baskın kemik kolun / bacağın altındaysa o uzuv, değilse gövde (baş dahil)
    static List<Deri> DeriHazirla(Animator an)
    {
        var kokler = new (Transform t, Parca p)[]
        {
            (an.GetBoneTransform(HumanBodyBones.LeftUpperArm), Parca.SolKol), (an.GetBoneTransform(HumanBodyBones.RightUpperArm), Parca.SagKol),
            (an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), Parca.SolBacak), (an.GetBoneTransform(HumanBodyBones.RightUpperLeg), Parca.SagBacak),
        };
        var l = new List<Deri>();
        foreach (var s in an.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var bw = s.sharedMesh.boneWeights;
            var bp = new Parca[s.bones.Length];
            for (int i = 0; i < s.bones.Length; i++)
            {
                bp[i] = Parca.Govde;
                if (s.bones[i] == null) continue;
                foreach (var (t, p) in kokler) if (t != null && s.bones[i].IsChildOf(t)) { bp[i] = p; break; }
            }
            var pr = new Parca[bw.Length];
            for (int i = 0; i < bw.Length; i++) pr[i] = bp[bw[i].boneIndex0];
            l.Add(new Deri { smr = s, parca = pr, m = new Mesh() });
        }
        return l;
    }

    // görünen zemin: noktanın 25 cm üstünden aşağı ilk yüzey (üstteki cisim zemin sayılmaz); derine batmış nokta için ışın cesedin
    // zemininin 50 cm üstünden başlar
    static float zeminRef;
    static float ZeminY(Vector3 p)
    {
        float bas = Mathf.Max(p.y + 0.25f, zeminRef + 0.5f);
        return Physics.Raycast(new Vector3(p.x, bas, p.z), Vector3.down, out var h, bas - p.y + 1.5f, 1 << Katman, QueryTriggerInteraction.Collide) ? h.point.y : float.NaN;
    }

    static (List<Vector3>, List<Parca>) Noktalar(List<Deri> deri, int adim = 3)
    {
        var v = new List<Vector3>(); var p = new List<Parca>();
        foreach (var d in deri)
        {
            d.smr.BakeMesh(d.m, false);
            var mt = d.smr.transform.localToWorldMatrix;
            var vv = d.m.vertices;
            for (int i = 0; i < vv.Length; i += adim) { v.Add(mt.MultiplyPoint3x4(vv[i])); p.Add(d.parca[i]); }
        }
        return (v, p);
    }

    class Olcu { public float[] enAz = new float[5]; public float alt15, destek, govdeAlt15; }

    // parça başına en alçak nokta - zemin (eksi = batma); 4 cm hücrelerdeki alt yüzün en alt %15'i ve <= 3 cm hücre oranı
    static Olcu Olc(List<Deri> deri, int adim = 3)
    {
        var o = new Olcu();
        for (int k = 0; k < 5; k++) o.enAz[k] = float.MaxValue;
        var alt = new Dictionary<(int, int), float>();
        var govdeAlt = new Dictionary<(int, int), float>();
        var (v, p) = Noktalar(deri, adim);
        for (int i = 0; i < v.Count; i++)
        {
            float z = ZeminY(v[i]);
            if (float.IsNaN(z)) continue;
            float g = v[i].y - z;
            int k = (int)p[i];
            if (g < o.enAz[k]) o.enAz[k] = g;
            var hk = (Mathf.FloorToInt(v[i].x / 0.04f), Mathf.FloorToInt(v[i].z / 0.04f));
            if (!alt.TryGetValue(hk, out float e) || g < e) alt[hk] = g;
            if (k == (int)Parca.Govde && (!govdeAlt.TryGetValue(hk, out float eg) || g < eg)) govdeAlt[hk] = g;
        }
        for (int k = 0; k < 5; k++) if (o.enAz[k] == float.MaxValue) o.enAz[k] = 0f;
        var s = alt.Values.OrderBy(x => x).ToList();
        int k15 = Mathf.Max(1, s.Count * 15 / 100);
        o.alt15 = s.Count > 0 ? s.Take(k15).Average(x => Mathf.Max(0f, x)) : 0f;
        var sg = govdeAlt.Values.OrderBy(x => x).ToList();
        o.govdeAlt15 = sg.Count > 0 ? sg.Take(Mathf.Max(1, sg.Count * 15 / 100)).Average(x => Mathf.Max(0f, x)) : 0f;
        o.destek = s.Count(x => x <= 0.03f) / (float)Mathf.Max(1, s.Count);
        return o;
    }

    static string Ozet(Olcu o) => string.Format(C, "en alcak cm govde {0:F1}, sol kol {1:F1}, sag kol {2:F1}, sol bacak {3:F1}, sag bacak {4:F1}; alt %15 {5:F1} cm, govde alt %15 {7:F1} cm, destek {6:F3}",
        o.enAz[0] * 100f, o.enAz[1] * 100f, o.enAz[2] * 100f, o.enAz[3] * 100f, o.enAz[4] * 100f, o.alt15 * 100f, o.destek, o.govdeAlt15 * 100f);
}
