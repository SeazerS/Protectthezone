// ============================================================ 08.12 fragman 14 ek modlari (yama14.py TanitimCek14.cs'nin sonuna ekler)
// golge_fener: Sehir, sebeke cokuk; jeneratorun calisma lambasi golge kadini gostermez, fener gosterir (kamasir, magnumla kafadan)
// bombaci_sersem: Sehir; pimi cekilmis bombaci oyuncuya kosar, dibinde indirilir, dusen bomba patlar, oyuncu sersemler
// her iki modda olaylar.txt'ye: sersem|siddet|kesim|vinyet (kurguda ses bogulsun), golge|alfa|fenerde|isik
public static partial class TanitimCek14
{
    static string sonSersem = "", sonGolge = "";
    static Dusman gfKadin;
    static bool gfTut;

    // her kare: sersemlik / golge durumu olaya; golge_fener'de kadin fener yanana kadar yerinde, destek cipi gizli
    static void EkGuncelle()
    {
        if (!EditorApplication.isPlaying || !kayit || cikti == null) return;
        try
        {
            string s = SersemEtkisi.Suruyor
                ? SersemEtkisi.Siddet.ToString("F3", IC) + "|" + SersemEtkisi.SuzgecKesimi.ToString("F0", IC) + "|" + SersemEtkisi.VinyetAlfa.ToString("F3", IC)
                : "";
            if (s != sonSersem) { olaylar.Add((vKare - 1) + "|sersem|" + (s == "" ? "bitti" : s)); sonSersem = s; }
            if (gfKadin != null)
            {
                var gz = gfKadin.GetComponent<GolgeZombi>();
                if (gz != null)
                {
                    string g = Al<float>(gz, "alfa").ToString("F2", IC) + "|" + (gz.Fenerde ? 1 : 0) + "|" + gz.IsikDegeri.ToString("F2", IC);
                    if (g != sonGolge) { olaylar.Add((vKare - 1) + "|golge|" + g); sonGolge = g; }
                }
                if (gfTut && !gfKadin.OlduMu) Durdur(gfKadin);
            }
            if (mod == "golge_fener")
                foreach (var jd in Object.FindObjectsOfType<JeneratorDestegi>())
                {
                    var f = Alan(typeof(JeneratorDestegi), "grup");
                    var cg = f != null ? f.GetValue(jd) as CanvasGroup : null;
                    if (cg != null) cg.alpha = 0f;
                }
        }
        catch (Exception e) { L("EkGuncelle " + e.Message); EditorApplication.update -= EkGuncelle; }
    }

    // GolgeZombi.IsikOlc'un jenerator disi kismi (nokta / spot, menzil + koni)
    static float SokakIsigi(Vector3 p)
    {
        float t = 0f;
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l == null || !l.enabled || l.intensity <= 0.01f || l.type == LightType.Directional || OyuncuIsigi(l)) continue;
            Vector3 fark = p - l.transform.position; float u = fark.magnitude;
            if (u > l.range || u < 0.001f) continue;
            float att = 1f - u / l.range; att *= att;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, fark / u), yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                att *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            t += l.intensity * att * 0.09f;
        }
        return t;
    }

    // golge kadinin uzerine dusen isiklar (GolgeZombi.IsikOlc ile ayni kaba hesap) + gece agirligi + sebeke durumu
    static void IsikTani(Vector3 p)
    {
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        L($"isik tani: gece {(gun != null ? gun.GeceAgirligi.ToString("F2") : "-")} sebeke {(ElektrikSebekesi.Aktif != null ? ElektrikSebekesi.Aktif.name : "-")}");
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l == null || !l.enabled || l.intensity <= 0.01f || l.type == LightType.Directional) continue;
            float u = Vector3.Distance(p, l.transform.position);
            if (u > l.range) continue;
            float att = 1f - u / l.range; att *= att;
            if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, (p - l.transform.position).normalized) > l.spotAngle * 0.5f) continue;
            string yol = l.name; for (var t = l.transform.parent; t != null && yol.Length < 90; t = t.parent) yol = t.name + "/" + yol;
            L($"  isik {yol} {l.type} guc {l.intensity:F2} menzil {l.range:F1} uzak {u:F1} katki {l.intensity * att * 0.09f:F3}");
        }
    }

    static void TekAtes(int silah, Func<Dusman> hedef, char tur)
    {
        var h = hedef();
        if (h == null || h.OlduMu) return;
        BakZombi(h, tur);
        Ates(silah, h, tur);
    }

    static void GolgeFenerPlani()
    {
        EditorApplication.update += EkGuncelle;
        hudSade = true;
        savunmaKoru = true;
        HudSeviye(1, false, true, true, true);
        pitchEnAz = -14f; pitchEnCok = 14f;
        SilahSec(2); SarjorDoldur(2);
        Fener(false);
        Vector3 kadinYer = Vector3.zero;
        Sonra(20, () =>
        {
            // sebeke oyun kurulunca coker (ilk denemede plan basinda cagrildi, sokak lambalari yanik kaldi)
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            // 3. deneme (Fable, 09.12): trafolarin yaninda sokak lambalari jeneratorden yanmaya devam ediyor ve golgeyi zaten aciyor
            // (calisma lambasi konisinde en karanlik nokta bile 1.07, esik 0.9): lambasiz karanlik nokta (isik < 0.12, gorunurluk <= 0.2)
            var jen = SavunmaNoktasi.Hepsi.Where(s => s != null).Select(s => s.transform.position).ToList();
            Vector3 bas = fpc.transform.position, goz = bas; float enIyi = float.MaxValue, isikDeger = -1f; bool bulundu = false;
            for (float r = 8f; r <= 44f && !bulundu; r += 4f)
                for (int ai = 0; ai < 24; ai++)
                {
                    Vector3 q = bas + IleriYaw(ai * 15f) * r;
                    if (!NavMesh.SamplePosition(q, out NavMeshHit hq, 1.0f, NavMesh.AllAreas) || Mathf.Abs(hq.position.y - bas.y) > 0.6f) continue;
                    if (jen.Any(j => Vector3.Distance(j, hq.position) < 12f)) continue;
                    float isik = SokakIsigi(hq.position + Vector3.up * 1.2f);
                    if (isik >= 0.12f) continue;
                    Vector3 yon = bas - hq.position; yon.y = 0f;
                    Vector3 g = GozYeri(hq.position, Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg, 9.5f, hq.position + Vector3.up * 1.3f);
                    if (Vector3.Distance(g, hq.position) < 7f || !Acik(g + Vector3.up * 1.6f, hq.position + Vector3.up * 1.3f)) continue;
                    // 4. deneme: harita kenarinda arkasi bos gokyuzuydu: kadinin 3-18 m arkasinda bina / duvar olsun, iki yaninda da yapi
                    Vector3 ileriK = hq.position - g; ileriK.y = 0f; ileriK.Normalize();
                    Vector3 kg = hq.position + Vector3.up * 1.5f;
                    if (!Physics.Raycast(kg, ileriK, out RaycastHit hArka, 18f, ~0, QueryTriggerInteraction.Ignore) || hArka.distance < 3f) continue;
                    Vector3 yanK = Vector3.Cross(Vector3.up, ileriK);
                    if (!Physics.Raycast(kg, yanK, 14f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(kg, -yanK, 14f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float puan = isik + r * 0.002f;
                    if (puan < enIyi) { enIyi = puan; kadinYer = hq.position; goz = g; isikDeger = isik; bulundu = true; }
                }
            if (!bulundu) { L("HATA lambasiz karanlik nokta bulunamadi"); hata++; return; }
            Isinla(goz);
            Vector3 bak = kadinYer - goz; bak.y = 0f;
            float y0 = Mathf.Atan2(bak.x, bak.z) * Mathf.Rad2Deg;
            fpc.transform.rotation = Quaternion.Euler(0f, y0, 0f);
            Bak(y0, 3f);
            L($"golge_fener: karanlik nokta isik {isikDeger:F2} kadin {kadinYer} goz {goz} uzak {Vector3.Distance(goz, kadinYer):F1}, en yakin jenerator {jen.Min(j => Vector3.Distance(j, kadinYer)):F1} m");
        });
        Sonra(90, () =>
        {
            Seg("golge_fener");
            Temizle();
            yemHedef.transform.position = fpc.transform.position + (kadinYer - fpc.transform.position).normalized * 1.2f;
            gfKadin = ZombiKoyMutlak(kadinYer, cam.transform.position, Kadin(), yemHedef);
            gfTut = true;
            BakZombi(gfKadin, 'G');
            IsikTani(kadinYer + Vector3.up * 1.2f);
        });
        Sonra(20, () => IsikTani(kadinYer + Vector3.up * 1.2f));
        // karanlikta lambanin altinda: neredeyse gorunmez
        Sonra(30, () => { Olay("gf_fener"); Fener(true); gfTut = false; });
        Sonra(30, () => TekAtes(2, () => gfKadin, 'K'));
        Sonra(14, () => TekAtes(2, () => gfKadin, 'K'));
        Sonra(14, () => TekAtes(2, () => gfKadin, 'G'));
        Sonra(45, () => { Seg("son"); L("golge_fener bitti"); });
    }

    // incele14: Sehir, sokak lambasinin hemen onunde (lamba arkada-ustte, silahin bize donuk yuzu aydinlik), destek bolgesi disinda,
    // gorev karti kapandiktan sonra magnum cevirme (mc_bas), sonra sniper dugme ayari (sa_bas); goruş acisi oyunun kendisi
    static bool OyuncuIsigi(Light l)
    {
        for (Transform t = l.transform; t != null; t = t.parent)
            if (t.name.StartsWith("CalismaLambasi_") || t.name.StartsWith("UyariLambasi_")) return true;
        return l.GetComponentInParent<SavunmaNoktasi>() != null || l.GetComponentInParent<JeneratorDestegi>() != null
            || l.GetComponentInParent<ElFeneri>() != null || l.GetComponentInParent<SilahGucEfekti>() != null
            || l.GetComponentInParent<FirstPersonController>() != null;
    }

    static void Incele14Plani()
    {
        EditorApplication.update += EkGuncelle;
        hudSade = true;
        savunmaKoru = true;
        DestekKapat();
        HudSeviye(1, false, true, true, true);
        pitchEnAz = -20f; pitchEnCok = 20f;
        SilahSec(0); SarjorDoldur(0);
        Sonra(10, () =>
        {
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
            Temizle();
            var jen = SavunmaNoktasi.Hepsi.Where(s => s != null).Select(s => s.transform.position).ToList();
            Vector3 bas = fpc.transform.position;
            Light enIyi = null; float enIyiU = float.MaxValue; Vector3 yer = bas;
            foreach (var l in Object.FindObjectsOfType<Light>())
            {
                if (l == null || !l.enabled || l.intensity < 0.3f || l.type == LightType.Directional || OyuncuIsigi(l)) continue;
                Vector3 lp = l.transform.position;
                if (lp.y < bas.y + 2.5f || lp.y > bas.y + 7f) continue;
                if (!NavMesh.SamplePosition(new Vector3(lp.x, bas.y, lp.z), out NavMeshHit h, 1.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(h.position.y - bas.y) > 0.6f || jen.Any(j => Vector3.Distance(j, h.position) < 13f)) continue;
                float u = Vector3.Distance(h.position, bas);
                if (u < enIyiU) { enIyiU = u; enIyi = l; yer = h.position; }
            }
            if (enIyi == null) { L("HATA uygun sokak lambasi yok"); hata++; return; }
            // lambanin dibinden en acik yone 1.1 m adim, yuz o yone: lamba arkada
            Vector3 goz0 = yer + Vector3.up * 1.5f;
            float yaw = 0f, enUzun = -1f;
            for (int i = 0; i < 24; i++) { float a = i * 15f, m = Isin(goz0, a, 30f); if (m > enUzun) { enUzun = m; yaw = a; } }
            Vector3 p = yer + IleriYaw(yaw) * 1.1f;
            if (NavMesh.SamplePosition(p, out NavMeshHit hp, 1.0f, NavMesh.AllAreas)) p = hp.position;
            Isinla(p);
            fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bak(yaw, 4f);
            L($"incele14: lamba {enIyi.name} {enIyi.type} guc {enIyi.intensity:F2} yer {yer} oyuncu {p} yaw {yaw} acik {enUzun:F0} m, jenerator en yakin {jen.Min(j => Vector3.Distance(j, p)):F1} m");
        });
        // gorev karti kapansin (oyun basinda ~4 sn)
        Sonra(170, () => { Seg("magnum_cevir"); SilahSec(2); SarjorDoldur(2); });
        Kosulla(25, () => !SilahDegistirme.Suruyor, () => { bool b = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat(); Olay("mc_bas", b.ToString()); L("magnum inceleme " + b); });
        Kosulla(30, EnFazla(() => !SilahInceleme.Suruyor, 150), () => Olay("mc_son"));
        Sonra(15, () => { Seg("sniper_ayar"); SilahSec(3); SarjorDoldur(3); });
        Kosulla(25, () => !SilahDegistirme.Suruyor, () => { bool b = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat(); Olay("sa_bas", b.ToString()); L("sniper inceleme " + b); });
        Kosulla(30, EnFazla(() => !SilahInceleme.Suruyor, 160), () => Olay("sa_son"));
        Sonra(20, () => { Seg("son"); L("incele14 bitti"); });
    }

    static void BombaciSersemPlani()
    {
        EditorApplication.update += EkGuncelle;
        hudSade = true;
        savunmaKoru = true;
        DestekKapat();
        HudSeviye(1, false, true, true, true);
        pitchEnAz = -14f; pitchEnCok = 12f;
        anaYaw = 0f; Bak(anaYaw, 0f);
        SilahSec(0); SarjorDoldur(0);
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
        Dusman z = null;
        Sonra(40, () =>
        {
            Seg("bombaci_sersem");
            Temizle();
            z = ZombiKoy(10f, 0.3f, Asker(), anaYaw);
            ZombiKoy(11.5f, -1.5f, Polis(), anaYaw);
            ZombiKoy(12f, 1.6f, Kadin(), anaYaw);
            BakZombi(z, 'G');
        });
        Sonra(4, () => { if (z != null) z.EnemyHeal(z.MaxCan * 0.5f); Olay("pim_istek"); });
        Kosulla(10, () => z == null || z.OlduMu || (z.GetComponent<BombaciAsker>() != null && z.GetComponent<BombaciAsker>().PimCekildi),
            () => { if (z != null && !z.OlduMu) z.heal = Mathf.Min(z.heal, 20f); Olay("pim_cekildi"); });
        // dibine gelince (2.8 m) kafadan indirilir; bombasi dustugu yerde patlar
        Kosulla(1, () => z == null || z.OlduMu || Uzak(z) < 2.8f, () => Olay("bs_atis", Uzak(z).ToString("F2", IC)));
        Sonra(0, () => TekAtes(0, () => z, 'K'));
        Sonra(3, () => TekAtes(0, () => z, 'K'));
        Sonra(3, () => TekAtes(0, () => z, 'G'));
        Sonra(4, () => { BakSabitle(); Bak(fpc.transform.eulerAngles.y, 7f); });
        Kosulla(1, () => SersemEtkisi.Suruyor, () => { Olay("bs_sersem", SersemEtkisi.Siddet.ToString("F2", IC)); L("sersem basladi " + SersemEtkisi.Siddet.ToString("F2", IC)); });
        Sonra(70, () => { Seg("son"); L("bombaci_sersem bitti sayac " + SersemEtkisi.Sayac + " son " + SersemEtkisi.SonSiddet.ToString("F2", IC)); });
    }
}
