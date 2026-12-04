# -*- coding: utf-8 -*-
# KelesTest.cs uretir: TanitimCek8 (fragman cekim duzenegi) + "keles" modu. Ayni senaryo eski ve yeni kodda kosar (yeni turler yansimayla).
# Senaryo (Karantina gece, HUD acik): (1) duvara dik 30 mermi, (2) duvara siyirarak 30 mermi, (3) yurueyen 4 zombiye seri, (4) bekleme
# (yanki kuyrugu + namlu dumani), (5) kare kaydi olmadan olcum (ates / bos kare suresi). Her karede olcum.tsv satiri.
# python yama_test.py   (cikti: KelesTest.cs)
import io, os
A = os.path.dirname(os.path.abspath(__file__))
kaynak = os.path.join(A, "..", "Arac_30_11_fragman7", "TanitimCek8.cs")
s = io.open(kaynak, encoding="utf-8-sig").read()


def degis(a, b):
    global s
    assert s.count(a) == 1, (a[:60], s.count(a))
    s = s.replace(a, b)


degis("public static class TanitimCek8", "public static class KelesTest")
degis('|| mod == "sniper8";', '|| mod == "sniper8" || mod == "keles";')
degis('        else if (mod == "sniper8") Sniper8Plani();', '        else if (mod == "sniper8") Sniper8Plani();\n        else if (mod == "keles") KelesPlani();')
degis("        SapmaSifirla();\n", "        if (mod != \"keles\") SapmaSifirla();\n")
degis("            if (kayit && yeniMod) GercekZamanBekle();", "            if (kayit && yeniMod && !perfOlcum) GercekZamanBekle();\n            if (mod == \"keles\" && oyunKuruldu) KelesKare();")
s = s.replace("TanitimCek8.", "KelesTest.")

YENI = r'''
    // ============================================================ 02.12 KELES HISSI OLCUMU
    static Ak47 ak;
    static bool tetik, perfOlcum, zombiAtes;
    static int atisSayisi, hedefAtis;
    static Func<Vector3> nisanNoktasi;
    static Vector3 duvarNokta, duvarNormal, baslangicK;
    static float baslangicYaw;
    static readonly List<string> olcum = new List<string>();
    static readonly List<double> perfAtes = new List<double>(), perfBos = new List<double>();
    static readonly System.Diagnostics.Stopwatch perfSaat = new System.Diagnostics.Stopwatch();
    static ParticleSystem dumanPs;

    static Type TipBul(string ad) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(ad)).FirstOrDefault(t => t != null);
    static int Sayac(string tip, string ozellik)
    {
        var t = TipBul(tip);
        var p = t != null ? t.GetProperty(ozellik, BindingFlags.Static | BindingFlags.Public) : null;
        return p != null ? (int)p.GetValue(null) : -1;
    }

    static void KelesPlani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true;
        DestekKapat(); KutulariKaldir();
        HudSeviye(2, false, panel: true);
        baslangicK = fpc.transform.position;
        baslangicYaw = fpc.transform.eulerAngles.y;
        Sonra(10, () => { SilahSec(0); SarjorDoldur(0); ak = Silah(0) as Ak47; });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Tani(); Seg("hazir"); });
        Sonra(5, () => { if (!DuvarBul()) { L("HATA duvar bulunamadi"); hata++; } });
        // (1) dik duvar
        Sonra(20, () => { Seg("dik"); BakNokta(() => duvarNokta + Vector3.up * 0.25f); });
        Sonra(15, () => Tetik(30));
        Kosulla(0, () => !tetik, () =>
        {
            L($"dik bitti: sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")}");
            var hepsi = Object.FindObjectsOfType<AudioSource>(true);
            var ks = hepsi.Where(a => a.name.StartsWith("KelesAtis")).ToList();
            L($"atis kaynaklari: {ks.Count} (klip atanmis {ks.Count(a => a.clip != null)}), katman {hepsi.Count(a => a.name.StartsWith("KelesKatman"))}, yanki kaynagi {hepsi.Count(a => a.name == "KelesYanki")}, ates sesi nesnesi {(ak.silahSesi != null ? ak.silahSesi.name : "-")}");
        });
        Sonra(40, () =>
        {
            var yerde = ak.Kovan_Prefab.Where(k => k != null && k.activeInHierarchy).Select(k => Vector3.Distance(new Vector3(k.transform.position.x, 0f, k.transform.position.z), new Vector3(fpc.transform.position.x, 0f, fpc.transform.position.z))).OrderBy(m => m).ToList();
            L($"dik + 1.3 sn: yerde kovan {olcum.Last().Split('\t')[11]}, aktif {olcum.Last().Split('\t')[10]}, oyuncuya yatay uzaklik medyan {(yerde.Count > 0 ? yerde[yerde.Count / 2] : -1):F1} m (en az {(yerde.Count > 0 ? yerde[0] : -1):F1}, en cok {(yerde.Count > 0 ? yerde[yerde.Count - 1] : -1):F1})");
        });
        Sonra(45, () => Seg("dik_sonu"));
        // (2) sıyırma
        Sonra(5, () => { if (!SiyirmaYeri()) L("siyirma yeri bulunamadi"); });
        Sonra(20, () => { Seg("siyirma"); });
        Sonra(10, () => Tetik(30));
        Kosulla(0, () => !tetik, () => L($"siyirma bitti: sekme {Sayac("Sekme", "Sayac")}"));
        Sonra(45, () => Seg("siyirma_sonu"));
        // (3) zombiler
        Sonra(5, () =>
        {
            Seg("zombi");
            Isinla(baslangicK);
            float yaw = AcikYaw(20f);
            fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f); Bak(yaw, 2f);
            ZombiKoy(10f, -1.6f, Polis(), yaw); ZombiKoy(11.5f, 1.4f, Kadin(), yaw); ZombiKoy(12.5f, -0.2f, Parazit(), yaw); ZombiKoy(13.5f, 2.6f, Izci(), yaw);
        });
        Sonra(20, () => { nisanNoktasi = ZombiNisan; zombiAtes = true; Tetik(90); });
        Kosulla(0, () => !tetik, () => L($"zombi bitti: seri sarsma {Sayac("SilahTemel", "SeriSarsmaSayisi")} canli {Dusman.Hepsi.Count(d => d != null && !d.OlduMu)}"));
        // (4) bekleme: yankı + duman
        Sonra(1, () => Seg("bekle"));
        Sonra(100, () => L($"bekleme sonu: yanki {Sayac("Ak47", "KuyrukSayisi")} duman parcacik {DumanSay()}"));
        // (5) kare kaydı olmadan ölçüm
        Sonra(5, () =>
        {
            Seg("perf"); kayit = false; perfOlcum = true; Temizle();
            float yaw = fpc.transform.eulerAngles.y;
            for (int i = 0; i < 5; i++) ZombiKoy(10f + i * 1.3f, -2f + i, Karisik(i), yaw);
        });
        Sonra(60, () => { perfSaat.Restart(); nisanNoktasi = ZombiNisan; zombiAtes = true; Tetik(60); });
        Kosulla(0, () => !tetik, () => { });
        Sonra(60, () =>
        {
            L($"PERF kare (ms) ates medyan {Medyan(perfAtes):F2} %90 {Yuzde(perfAtes, 0.9):F2} (n {perfAtes.Count}) | bos medyan {Medyan(perfBos):F2} %90 {Yuzde(perfBos, 0.9):F2} (n {perfBos.Count})");
            File.WriteAllLines(Path.Combine(cikti, "olcum.tsv"), olcum);
            Ozet();
        });
    }

    static double Medyan(List<double> x) { if (x.Count == 0) return -1; var y = x.OrderBy(v => v).ToList(); return y[y.Count / 2]; }
    static double Yuzde(List<double> x, double q) { if (x.Count == 0) return -1; var y = x.OrderBy(v => v).ToList(); return y[Math.Min(y.Count - 1, (int)(y.Count * q))]; }

    static Vector3 ZombiNisan()
    {
        var h = EnYakinCanli();
        return h != null ? Nokta(h, 'G') : cam.transform.position + cam.transform.forward * 10f;
    }

    static void Tetik(int n) { tetik = true; hedefAtis = atisSayisi + n; Olay("tetik", n.ToString()); }

    static void Tani()
    {
        if (ak == null) { L("HATA keles yok"); hata++; return; }
        L($"keles: aralik {ak.dısarıdaAtesSıklıgı} guc {ak.power} sarjor {ak.sarjorMermi} kovan havuzu {ak.Kovan_Prefab?.Length}");
        var k0 = ak.Kovan_Prefab != null && ak.Kovan_Prefab.Length > 0 ? ak.Kovan_Prefab[0] : null;
        if (k0 != null)
        {
            var rb = k0.GetComponent<Rigidbody>();
            L($"kovan ornek: {k0.name} bilesenler [{string.Join(", ", k0.GetComponents<Component>().Select(c => c.GetType().Name))}] kutle {(rb != null ? rb.mass : -1):F3} carpisma {(rb != null ? rb.collisionDetectionMode.ToString() : "-")} olcek {k0.transform.lossyScale.x:F3}");
        }
        foreach (var r in k0 != null ? k0.GetComponentsInChildren<Renderer>(true) : new Renderer[0]) L($"kovan malzeme: {string.Join(", ", r.sharedMaterials.Where(m => m != null).Select(m => m.name))}");
        L($"atis sesi: {(ak.silahSesi != null && ak.silahSesi.clip != null ? ak.silahSesi.clip.name : "-")} ses {ak.silahSesi?.volume:F2} 2B/3B {ak.silahSesi?.spatialBlend:F1} yanki {ak.silahSesi?.reverbZoneMix:F1} oncelik {ak.silahSesi?.priority}");
        var kut = SesKutuphanesi.Al();
        foreach (var ad in new[] { "kelesMekanik", "kelesGovde", "kelesKuyruk", "kovanDusme", "sekme" })
        {
            var f = typeof(SesKutuphanesi).GetField(ad);
            object v = f != null ? f.GetValue(kut) : null;
            string d = v == null ? "YOK" : v is AudioClip c ? c.name + " " + c.length.ToString("F2") + " sn" : v is AudioClip[] a ? a.Length + " klip (" + string.Join(", ", a.Where(x => x != null).Select(x => x.name)) + ")" : "?";
            L($"kutuphane {ad}: {d}");
        }
    }

    // göz hizasında dik bakan, 6-14 m'de sert bir cephe
    static bool DuvarBul()
    {
        Vector3 goz = cam.transform.position;
        float enIyi = float.MaxValue;
        for (int i = 0; i < 72; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 5f, 0f) * Vector3.forward;
            if (!Physics.Raycast(goz, d, out RaycastHit h, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (h.distance < 6f || h.distance > 14f || Mathf.Abs(h.normal.y) > 0.2f || Vector3.Dot(-d, h.normal) < 0.92f) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            var y = h.collider.GetComponentInParent<YuzeySesi>();
            if (y != null && y.tur != YuzeySesi.Tur.Beton && y.tur != YuzeySesi.Tur.Metal) continue;
            float puan = Mathf.Abs(h.distance - 9f);
            if (puan < enIyi) { enIyi = puan; duvarNokta = h.point; duvarNormal = h.normal; }
        }
        if (enIyi == float.MaxValue) return false;
        L($"duvar {duvarNokta} normal {duvarNormal} uzaklik {Vector3.Distance(goz, duvarNokta):F1}");
        return true;
    }

    // aynı yerden sokak boyunca bakınca yan cepheye 66-80 derece sıyırarak gelen nokta (6-18 m)
    static bool SiyirmaYeri()
    {
        Vector3 goz = cam.transform.position;
        float enIyi = float.MaxValue; Vector3 nokta = Vector3.zero; float aci0 = 0f;
        for (int i = 0; i < 180; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 2f, 0f) * Quaternion.Euler(-4f, 0f, 0f) * Vector3.forward;
            if (!Physics.Raycast(goz, d, out RaycastHit h, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (h.distance < 6f || h.distance > 18f || Mathf.Abs(h.normal.y) > 0.25f) continue;
            if (h.collider.GetComponentInParent<Dusman>() != null) continue;
            var y = h.collider.GetComponentInParent<YuzeySesi>();
            if (y != null && y.tur != YuzeySesi.Tur.Beton && y.tur != YuzeySesi.Tur.Metal) continue;
            float aci = Vector3.Angle(-d, h.normal);
            if (aci < 66f || aci > 80f) continue;
            float puan = Mathf.Abs(aci - 74f) + Mathf.Abs(h.distance - 10f) * 0.5f;
            if (puan < enIyi) { enIyi = puan; nokta = h.point; aci0 = aci; }
        }
        if (enIyi == float.MaxValue) return false;
        siyirmaNokta = nokta;
        BakNokta(() => siyirmaNokta);
        L($"siyirma noktasi {nokta}, gelis acisi {aci0:F0} derece, {Vector3.Distance(goz, nokta):F1} m");
        return true;
    }
    static Vector3 siyirmaNokta;

    // her kare: tetik basılıysa atış aralığına göre ateş; ölçüm satırı
    static void KelesKare()
    {
        if (ak == null) return;
        if (perfOlcum)
        {
            double ms = perfSaat.Elapsed.TotalMilliseconds; perfSaat.Restart();
            if (seg == "perf" && ms > 0 && ms < 2000) (tetik ? perfAtes : perfBos).Add(ms);
        }
        if (tetik)
        {
            if (nisanNoktasi != null) { var p = nisanNoktasi(); BakNokta(() => p); }
            if (Al<int>(ak, "kalanMermi") <= 0) SarjorDoldur(0);
            if (Time.time > Al<float>(ak, "ıcerideAtesSıklıgı") && ak.atesEdebilirMi)
            {
                Cagir(ak, "TetikCek");
                atisSayisi++;
            }
            bool zombiBitti = zombiAtes && !Dusman.Hepsi.Any(d => d != null && !d.OlduMu);
            if (atisSayisi >= hedefAtis || zombiBitti) { tetik = false; zombiAtes = false; nisanNoktasi = null; Olay("tetik", "birak"); }
        }
        Olcum();
    }

    static int DumanSay()
    {
        if (dumanPs == null && ak != null) { var t = ak.AtesParticle != null ? ak.AtesParticle.transform.Find("NamluDumani") : null; if (t != null) dumanPs = t.GetComponent<ParticleSystem>(); }
        return dumanPs != null ? dumanPs.particleCount : -1;
    }

    static void Olcum()
    {
        int calan = 0;
        foreach (var a in ak.GetComponentsInChildren<AudioSource>(true))
            if (a.isPlaying && a.clip != null && ak.silahSesi != null && a.clip == ak.silahSesi.clip) calan++;
        int kovanAktif = 0, kovanYerde = 0;
        float yer = fpc.transform.position.y;
        if (ak.Kovan_Prefab != null)
            foreach (var k in ak.Kovan_Prefab)
            {
                if (k == null || !k.activeInHierarchy) continue;
                kovanAktif++;
                var rb = k.GetComponent<Rigidbody>();
                if ((rb == null || rb.velocity.magnitude < 0.25f) && Physics.Raycast(k.transform.position + Vector3.up * 0.05f, Vector3.down, out RaycastHit zh, 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore)) kovanYerde++;
            }
        var kam = KameraTepmesi.Instance;
        var vk = Object.FindObjectOfType<Cinemachine.CinemachineVirtualCamera>();
        int isik = 0;
        var ik = GameObject.Find("KivilcimIsiklari");
        if (ik != null) foreach (var l in ik.GetComponentsInChildren<Light>()) if (l.enabled) isik++;
        olcum.Add(string.Join("\t", vKare, kare, seg, Time.time.ToString("F3", IC), atisSayisi, tetik ? 1 : 0, calan,
            kam != null ? kam.Darbe.magnitude.ToString("F3", IC) : "-", vk != null ? vk.m_Lens.FieldOfView.ToString("F2", IC) : "-",
            Al<float>(fpc, "_cinemachineTargetPitch").ToString("F2", IC), kovanAktif, kovanYerde,
            Sayac("Sekme", "Sayac"), Sayac("KovanSesi", "Sayac"), Sayac("Ak47", "KuyrukSayisi"), Sayac("SilahTemel", "SeriSarsmaSayisi"), DumanSay(), isik,
            Dusman.Hepsi.Count(d => d != null && !d.OlduMu)));
    }

    static void Ozet()
    {
        // ateş sırasında üst üste çalan atış sesi, kovanların yere inişi, kamera titremesinin seriyle büyümesi
        var satir = olcum.Select(l => l.Split('\t')).Where(p => p.Length > 18).ToList();
        foreach (var sg in new[] { "dik", "siyirma", "zombi" })
        {
            var a = satir.Where(p => p[2] == sg && p[5] == "1").ToList();
            if (a.Count == 0) continue;
            double ortCalan = a.Average(p => int.Parse(p[6]));
            int enCokCalan = a.Max(p => int.Parse(p[6]));
            var darbe = a.Select(p => double.Parse(p[7], IC)).ToList();
            int yarim = darbe.Count / 2;
            double ilk = darbe.Take(Math.Max(1, yarim)).Average(), son = darbe.Skip(yarim).DefaultIfEmpty(0).Average();
            int kovanEnCok = a.Max(p => int.Parse(p[10])), yerdeEnCok = satir.Where(p => p[2] == sg || p[2] == sg + "_sonu").Max(p => int.Parse(p[11]));
            L($"OZET {sg}: ust uste calan atis sesi ort {ortCalan:F2} en cok {enCokCalan} | kamera darbe ilk yari {ilk:F3} son yari {son:F3} | aktif kovan en cok {kovanEnCok}, yerde en cok {yerdeEnCok}");
        }
        L($"OZET sayaclar: sekme {Sayac("Sekme", "Sayac")} kovan sesi {Sayac("KovanSesi", "Sayac")} yanki {Sayac("Ak47", "KuyrukSayisi")} seri sarsma {Sayac("SilahTemel", "SeriSarsmaSayisi")}");
    }
}
'''
i = s.rstrip().rfind("}")
s = s[:i] + YENI.lstrip("\n")
io.open(os.path.join(A, "KelesTest.cs"), "w", encoding="utf-8", newline="\n").write(s)
print("KelesTest.cs yazildi", len(s.splitlines()), "satir")
