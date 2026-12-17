using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;

// GECICI (sadece kopyada, ses kapali) 17.12 optimizasyon: tam akis testi (AkisSehirTest / AkisTest, bot oynar) Unity Profiler acikken kosar.
// Her 2 karede bir kare profili okunur: betik metotlari (X.Update() vb.) ve ana isaretler icin kare basi sure (ms) + GC cop (bayt),
// kare suresi dagilimi, en agir 12 kare ve o karelerin en buyuk 6 kalemi. Rapor <akOut>\perf.txt (her 300 karede yeniden yazilir).
// -executeMethod PerfProfil.RunSehir | PerfProfil.RunKarantina (akis testinin kendi argumanlari aynen gecer)
public static class PerfProfil
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    sealed class Kalem { public double top, oz, gc; public long cagri; public int kare; public double enCok; }
    static readonly Dictionary<string, Kalem> kalem = new Dictionary<string, Kalem>();
    static readonly List<float> kareMs = new List<float>(), donguMs = new List<float>();
    static readonly List<(float ms, int kare, string ozet)> agir = new List<(float, int, string)>();
    static int sonraki = -1, okunan, adim;
    static double gcToplam;
    static int gcKare;
    static double jitToplam, jitBuKare, jitEnCok;
    static int jitKare;
    static string cikti;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void RunSehir() => Basla("AkisSehirTest");
    public static void RunKarantina() => Basla("AkisTest");

    static void Basla(string sinif)
    {
        cikti = Arg("-akOut") ?? "E:/ptz_out/perf";
        Directory.CreateDirectory(cikti);
        ProfilerDriver.ClearAllFrames();
        ProfilerDriver.profileEditor = false;
        ProfilerDriver.deepProfiling = false;
        ProfilerDriver.enabled = true;
        Profiler.enabled = true;
        EditorApplication.update += Topla;
        EditorApplication.quitting += Yaz;
        var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(sinif)).FirstOrDefault(t => t != null);
        if (tip == null) { File.WriteAllText(Path.Combine(cikti, "perf.txt"), "akis sinifi yok: " + sinif); EditorApplication.Exit(3); return; }
        tip.GetMethod("Run", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
    }

    static void Topla()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            int ilk = ProfilerDriver.firstFrameIndex, son = ProfilerDriver.lastFrameIndex;
            if (son < 0) return;
            if (sonraki < ilk) sonraki = ilk;
            // son kare yazilmakta olabilir; 2 karede bir okunur
            for (int f = sonraki; f < son; f += 2)
            {
                Oku(f);
                sonraki = f + 2;
            }
            if (++adim % 300 == 0) Yaz();
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "perf_hata.txt"), e.ToString()); }
    }

    static void Oku(int f)
    {
        using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName | HierarchyFrameDataView.ViewModes.HideEditorOnlySamples, HierarchyFrameDataView.columnTotalTime, false))
        {
            if (v == null || !v.valid) return;
            int kok = v.GetRootItemID();
            var cocuk = new List<int>();
            int dongu = -1;
            v.GetItemChildren(kok, cocuk);
            foreach (int c in cocuk) if (v.GetItemName(c) == "PlayerLoop") dongu = c;
            if (dongu < 0) return;
            okunan++;
            float ms = v.GetItemColumnDataAsFloat(dongu, HierarchyFrameDataView.columnTotalTime);
            kareMs.Add(v.frameTimeMs); donguMs.Add(ms);
            var buKare = new List<(string ad, float ms)>();
            double gcKareTop = 0;
            void Gez(int id, int derin, string yol)
            {
                string ad = v.GetItemName(id);
                float top = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
                float oz = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
                float gc = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnGcMemory);
                float cg = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnCalls);
                // ilk cagride derleme (Mono.JIT): ic ice olanlar bir kez sayilir
                if (ad == "Mono.JIT")
                {
                    jitToplam += top; jitBuKare += top;
                    return;
                }
                bool betik = ad.Contains("()") || ad.Contains("[Invoke]") || ad.Contains("Coroutine");
                bool ana = derin <= 2;
                if (ad == "GC.Alloc") gcKareTop += cg;
                if (betik || ana || ad.StartsWith("GC.") || ad.StartsWith("Physics") || ad.StartsWith("Animator") || ad.StartsWith("Instantiate") || ad.StartsWith("Destroy") || ad.StartsWith("Loading"))
                {
                    string anahtar = betik || ad.StartsWith("GC.") ? ad : (derin <= 1 ? ad : yol + " > " + ad);
                    if (!kalem.TryGetValue(anahtar, out var k)) kalem[anahtar] = k = new Kalem();
                    k.top += top; k.oz += oz; k.gc += gc; k.cagri += (long)cg; k.kare++; if (top > k.enCok) k.enCok = top;
                    if (betik || derin <= 2) buKare.Add((anahtar, top));
                }
                if (derin > 9) return;
                var cc = new List<int>();
                v.GetItemChildren(id, cc);
                foreach (int c in cc) Gez(c, derin + 1, derin == 0 ? ad : yol);
            }
            var ilkler = new List<int>();
            v.GetItemChildren(dongu, ilkler);
            jitBuKare = 0;
            foreach (int c in ilkler) Gez(c, 1, "PlayerLoop");
            if (jitBuKare > 1f) jitKare++;
            if (jitBuKare > jitEnCok) jitEnCok = jitBuKare;
            gcToplam += gcKareTop; gcKare++;
            if (agir.Count < 12 || ms > agir.Min(a => a.ms))
            {
                string oz = string.Join(", ", buKare.OrderByDescending(x => x.ms).Take(6).Select(x => $"{x.ad} {x.ms.ToString("F1", IC)}"));
                // 15 ms'yi asan karede 1.5 ms'den uzun her alt islem (Unity'nin kendi isaretleri dahil), girintili
                if (ms > 15f)
                {
                    var ay = new StringBuilder();
                    void Agac(int id, int derin)
                    {
                        float t = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
                        if (t < 1.5f || derin > 14) return;
                        ay.Append("\n        ").Append(new string(' ', 2 * derin)).Append(v.GetItemName(id)).Append(' ').Append(t.ToString("F1", IC));
                        var cc = new List<int>();
                        v.GetItemChildren(id, cc);
                        foreach (int c in cc) Agac(c, derin + 1);
                    }
                    foreach (int c in ilkler) Agac(c, 0);
                    oz += ay.ToString();
                }
                agir.Add((ms, f, oz));
                if (agir.Count > 12) agir.Remove(agir.OrderBy(a => a.ms).First());
            }
        }
    }

    static float Yuzde(List<float> l, float p) { if (l.Count == 0) return -1f; var s = l.OrderBy(x => x).ToList(); return s[Mathf.Clamp((int)(p * (s.Count - 1)), 0, s.Count - 1)]; }

    static void Yaz()
    {
        var sb = new StringBuilder();
        int n = Mathf.Max(1, okunan);
        sb.AppendLine($"okunan kare {okunan} (2 karede bir), PlayerLoop ms ort {(donguMs.Count > 0 ? donguMs.Average() : 0):F2} p50 {Yuzde(donguMs, 0.5f):F2} p95 {Yuzde(donguMs, 0.95f):F2} p99 {Yuzde(donguMs, 0.99f):F2} en cok {(donguMs.Count > 0 ? donguMs.Max() : 0):F1}");
        sb.AppendLine($"GC.Alloc cagrisi kare basi ort {(gcKare > 0 ? gcToplam / gcKare : 0):F1}");
        sb.AppendLine($"Mono.JIT (ilk cagride derleme) toplam {jitToplam:F0} ms, 1 ms'yi asan kare {jitKare}, tek karede en cok {jitEnCok:F1} ms (on derleme {(Type.GetType("OnDerleme, Assembly-CSharp") != null ? "var" : "yok")}, kapali {Arg("-onDerlemeYok") != null})");
        sb.AppendLine();
        sb.AppendLine("== BETIK METOTLARI: kare basi ort ms (toplam) | oz ms | GC bayt / kare | cagri / kare | en cok ms  (ms'e gore ilk 45)");
        foreach (var kv in kalem.Where(k => k.Key.Contains("()") || k.Key.Contains("[Invoke]") || k.Key.Contains("Coroutine")).OrderByDescending(k => k.Value.top).Take(45))
            sb.AppendLine($"  {kv.Value.top / n,8:F3} | {kv.Value.oz / n,7:F3} | {kv.Value.gc / n,9:F0} | {(double)kv.Value.cagri / n,6:F1} | {kv.Value.enCok,6:F1}  {kv.Key}");
        sb.AppendLine();
        sb.AppendLine("== BETIK METOTLARI: GC bayt / kare'ye gore ilk 30");
        foreach (var kv in kalem.Where(k => (k.Key.Contains("()") || k.Key.Contains("[Invoke]") || k.Key.Contains("Coroutine")) && k.Value.gc > 0).OrderByDescending(k => k.Value.gc).Take(30))
            sb.AppendLine($"  {kv.Value.gc / n,9:F0} B | {kv.Value.top / n,7:F3} ms  {kv.Key}");
        sb.AppendLine();
        sb.AppendLine("== ANA ISARETLER (derinlik <= 2): kare basi ort ms | en cok ms");
        foreach (var kv in kalem.Where(k => !(k.Key.Contains("()") || k.Key.Contains("[Invoke]") || k.Key.Contains("Coroutine"))).OrderByDescending(k => k.Value.top).Take(40))
            sb.AppendLine($"  {kv.Value.top / n,8:F3} | {kv.Value.enCok,6:F1} | GC {kv.Value.gc / n,8:F0}  {kv.Key}");
        sb.AppendLine();
        sb.AppendLine("== EN AGIR 12 KARE (PlayerLoop ms, profil kare no, en buyuk kalemler)");
        foreach (var a in agir.OrderByDescending(a => a.ms)) sb.AppendLine($"  {a.ms,7:F1} ms  kare {a.kare}: {a.ozet}");
        File.WriteAllText(Path.Combine(cikti, "perf.txt"), sb.ToString());
    }
}
