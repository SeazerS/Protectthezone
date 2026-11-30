# -*- coding: utf-8 -*-
# TanitimCek7.cs kopyasini TanitimCek8'e cevirir: sinematik kamera (oyuncu kontrolcusu kapali, dolly, alcak aci, tele), yeni modlar
# sinema8 (sokak dolly, siluet, fener yuzu + hamle, jenerator yakin, suru kosusu), yanki8 (kayit + dusuk aci dogus + tele yakin), boss8
# (oyunun boss sinematigi yeni sozle + yuz yakin plani). python yama8.py
import io, os
K = os.path.dirname(os.path.abspath(__file__))
p = os.path.join(K, "TanitimCek8.cs")
s = io.open(p, encoding="utf-8-sig").read()
bom = io.open(p, "rb").read(3) == b"\xef\xbb\xbf"


def degis(a, b, say=1):
    global s
    assert s.count(a) == say, (a[:60], s.count(a))
    s = s.replace(a, b)


degis("TanitimCek7", "TanitimCek8", s.count("TanitimCek7"))
degis('yeniMod = mod == "yeni_k" || mod == "gece" || mod == "sersem" || mod == "arayuz" || mod == "yanki7" || mod == "yeni_k2" || mod == "sehir6" || mod == "yanki7boss";',
      'yeniMod = mod == "yeni_k" || mod == "gece" || mod == "sersem" || mod == "arayuz" || mod == "yanki7" || mod == "yeni_k2" || mod == "sehir6" || mod == "yanki7boss"\n'
      '            || mod == "sinema8" || mod == "yanki8" || mod == "boss8";')
degis('string sahne = mod == "sehir6" ? "Assets/Scenes/SampleScene.unity"', 'string sahne = mod == "sehir6" || mod == "boss8" ? "Assets/Scenes/SampleScene.unity"')
degis("BossGirisi.BatchtaOyna = false;\n        Zorluk.Secili", 'BossGirisi.BatchtaOyna = mod == "boss8";\n        Zorluk.Secili')
degis("if (oyunKuruldu) { BakisGuncelle(); Animatorler(); EvreIzle(); SavunmaKoru(); HudSadeUygula(); }",
      "if (oyunKuruldu) { BakisGuncelle(); SinemaGuncelle(); Animatorler(); EvreIzle(); SavunmaKoru(); HudSadeUygula(); }")
degis('else if (mod == "yanki7boss") Yanki7BossPlani();\n        else Karantina6Plani();',
      'else if (mod == "yanki7boss") Yanki7BossPlani();\n        else if (mod == "sinema8") Sinema8Plani();\n        else if (mod == "yanki8") Yanki8Plani();\n'
      '        else if (mod == "boss8") Boss8Plani();\n        else Karantina6Plani();')
# sinemada oyuncu kontrolcusu kapali: Yuru / Dur girdisi yok sayilir, BakisGuncelle egimi kamera hedefine kendimiz yazariz

YENI = r'''
    // ============================================================ 30.11 FRAGMAN 7: SINEMATIK KAMERA
    // Oyuncu kontrolcusu ve karakter kontrolcusu kapanir: kamera kokunun yuksekligi, dolly (a -> b), dar aci; egim (pitch) kamera hedefine
    // elle yazilir (FirstPersonController.CameraRotation calismaz). Eski cekimlerde kamera hep goz hizasinda ve sabitti.
    static bool sinema;
    static Vector3 dollyA, dollyB, hedefKonumVarsayilan;
    static float dollyT0 = -1f, dollySure = 1f;
    static bool hedefKonumAlindi;

    static void Sinema(bool ac)
    {
        if (sinema == ac) return;
        sinema = ac;
        var cc = fpc.GetComponent<CharacterController>();
        var kt = fpc.CinemachineCameraTarget.transform;
        if (ac)
        {
            if (!hedefKonumAlindi) { hedefKonumVarsayilan = kt.localPosition; hedefKonumAlindi = true; }
            Dur();
            fpc.enabled = false; cc.enabled = false;
        }
        else
        {
            dollyT0 = -1f;
            kt.localPosition = hedefKonumVarsayilan;
            kt.localRotation = Quaternion.identity;
            cc.enabled = true; fpc.enabled = true;
            Fov(-1f);
        }
        Olay("sinema", ac ? "ac" : "kapa");
        L("sinema " + (ac ? "acik" : "kapali") + " kamera koku " + kt.localPosition);
    }

    // kamera kokunun yerden yuksekligi (oyuncu koku ayakta)
    static void KameraYukseklik(float h)
    {
        var kt = fpc.CinemachineCameraTarget.transform;
        kt.localPosition = new Vector3(hedefKonumVarsayilan.x, h, hedefKonumVarsayilan.z);
    }

    static void Dolly(Vector3 a, Vector3 b, float sure)
    {
        dollyA = a; dollyB = b; dollySure = Mathf.Max(0.01f, sure); dollyT0 = Time.time;
        fpc.transform.position = a;
        Physics.SyncTransforms();
    }

    static void SinemaGuncelle()
    {
        if (!sinema || fpc == null) return;
        if (dollyT0 >= 0f)
        {
            float u = Mathf.Clamp01((Time.time - dollyT0) / dollySure);
            u = u * u * (3f - 2f * u);
            fpc.transform.position = Vector3.Lerp(dollyA, dollyB, u);
        }
        float pitch = Al<float>(fpc, "_cinemachineTargetPitch");
        fpc.CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // zombi oldugu yerde kameraya hamle eder (vurus animasyonu dogrudan)
    static void Saldir(Dusman z)
    {
        if (z == null || z.OlduMu) return;
        z.Durdur(true);
        var an = z.GetComponentInChildren<Animator>();
        if (an != null) { an.speed = 1.1f; an.CrossFadeInFixedTime("Saldiri", 0.1f, 0, 0f); }
        Olay("saldiri", z.name.Replace("(Clone)", ""));
    }

    static Vector3 ZeminY(Vector3 p) => Navda(p);

    // ------------------------------------------------------------ sinema8: Karantina gece, bes sinematik plan
    static void Sinema8Plani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        HudSeviye(0);
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        P0 = Navda(baslangic + ileri * ArgF("-tcPay", 2f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        pitchEnAz = -45f; pitchEnCok = 45f;
        yemHedef.transform.position = P0 + ileri * 0.5f;
        SilahSec(0);
        L($"sinema8 P0 {P0} yaw {anaYaw:F0} on {Isin(P0 + Vector3.up * 1.5f, anaYaw, 90f):F0} m");
        Sonra(12, () => SilahGorunur(false));
        // 1) sokak: bos sokakta yavas ilerleyen alcak kamera; uzakta siluetler lambanin altina girer
        Sonra(5, () =>
        {
            Seg("sokak_dolly");
            Sinema(true); KameraYukseklik(1.2f); Fov(ArgF("-tcDollyFov", 46f));
            Bak(anaYaw, 1.5f);
            Dolly(P0 - ileri * 1.0f, P0 + ileri * 5.5f, 8f);
        });
        Sonra(60, () => { for (int i = 0; i < 5; i++) ZombiKoyMutlak(Navda(P0 + ileri * (26f + (i % 3) * 3f) + sag * (-4f + i * 2f)), P0, i == 2 ? Parazit() : Sivil(i), yemHedef); Olay("siluet_dogdu"); });
        Sonra(175, () => { });
        // 2) siluet: yere yakin kamera, kalabalik lambanin altindan gelir
        Sonra(5, () =>
        {
            Seg("siluet"); Temizle();
            Dolly(P0, P0 + ileri * 0.3f, 5f); KameraYukseklik(0.5f); Fov(40f); Bak(anaYaw, -5f);
            for (int i = 0; i < 8; i++) ZombiKoyMutlak(Navda(P0 + ileri * (14f + (i % 4) * 2.6f + (i / 4) * 3.2f) + sag * (-4f + i * 1.15f)), P0, i % 3 == 0 ? Parazit() : Sivil(i), yemHedef);
        });
        Sonra(140, () => { });
        // 3) fener: sebeke cokuk, fener suzerek yuzu bulur, zombi kameraya hamle eder
        Sonra(5, () =>
        {
            Seg("fener_hazir"); Temizle();
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(true);
            Dolly(P0, P0, 1f); KameraYukseklik(1.55f); Fov(50f);
            Bak(anaYaw - 42f, 8f);
            z1 = Dondur(ZombiKoyMutlak(Navda(P0 + ileri * 2.7f + sag * 0.35f), P0, Kadin(), yemHedef));
            Fener(true);
        });
        Sonra(22, () => { Seg("fener_yuz"); donusHizi = 80f; if (z1 != null) BakZombi(z1, 'K'); });
        Sonra(38, () => Saldir(z1));
        Sonra(16, () => Yavas(0.45f));
        Sonra(34, () => { Yavas(1f); donusHizi = 220f; Fener(false); if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false); });
        // 4) jenerator yakin plan: alcak kamera, zombi vurur, kivilcim
        Sonra(5, () =>
        {
            Seg("jen_yakin"); Temizle();
            var ap = gm.EnemyAttackPoint[0]; Vector3 apP = ap.transform.position;
            Vector3 g = GozYeri(apP, anaYaw + 180f, 3.4f, apP + Vector3.up * 0.9f);
            Vector3 yon = apP - g; yon.y = 0f; yon.Normalize();
            Dolly(g, g + yon * 0.6f, 6f); KameraYukseklik(0.8f); Fov(42f);
            BakNokta(() => apP + Vector3.up * 0.85f);
            Vector3 zp = Navda(apP + Vector3.Cross(Vector3.up, yon) * 5.5f + yon * -1f);
            z1 = ZombiKoyMutlak(zp, apP, Polis(), ap.gameObject, 600f);
            L($"jen yakin: kamera {g} zombi {zp} ap {apP}");
        });
        Sonra(165, () => { });
        // 5) suru kosusu: yere yakin genis aci, 18 zombi ustune kosar, yaklasinca agir cekim
        Sonra(5, () =>
        {
            Seg("suru_kosu"); Temizle();
            Isinla(P0);
            Dolly(P0, P0, 1f); KameraYukseklik(0.55f); Fov(58f); Bak(anaYaw, -7f);
            yemHedef.transform.position = P0 + ileri * 0.4f;
            for (int i = 0; i < 18; i++)
                ZombiKoyMutlak(Navda(P0 + ileri * (19f + (i % 6) * 2.2f + (i / 6) * 2.8f) + sag * (-5f + (i % 6) * 2f + (i / 6) * 0.7f)), P0, i % 2 == 0 ? Parazit() : Sivil(i), yemHedef);
        });
        Kosulla(10, EnFazla(() => Dusman.Hepsi.Any(d => d != null && !d.OlduMu && Vector3.Distance(d.transform.position, P0) < 4.2f), 420), () => { Yavas(0.3f); Olay("suru_yavas"); });
        Sonra(75, () => { Yavas(1f); Seg("son"); Sinema(false); L("sinema8 bitti"); });
    }

    // ------------------------------------------------------------ yanki8: dalga 1 kaydi (yanki7 ile ayni), sonra iki yeni aci
    // Rezonans 7 m sabit: kamera (oyuncu) yankiya 7 m'den yakin olursa yanki beyazlar. Yakin plan dar aciyla (tele) alinir.
    static void Yanki8Plani()
    {
        Gece(); OrtamErtele();
        yp = gm.GetComponent<YankiProtokolu>();
        if (yp == null) { L("YankiProtokolu yok"); Bitir(4); return; }
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        Vector3 ileri = IleriYaw(anaYaw), sag = SagYaw(anaYaw);
        P0 = Navda(baslangic + ileri * ArgF("-tcPay", 2f) + sag * ArgF("-tcYan", 0f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        HudSeviye(1, true, panel: true, vurgu: true, seri: true);
        pitchEnAz = -45f; pitchEnCok = 45f;
        yemSabit = new GameObject("YankiYem"); yemSabit.transform.position = P0 + ileri * 1.5f;
        const float CAN1 = 55f;
        Sonra(20, () => { Seg("kart1"); SilahSec(0); SarjorDoldur(0); Fener(true); Cagir(gm, "LoadStage", 0, 2.5f, false); gm.StopAllCoroutines(); });
        Sonra(95, () =>
        {
            Seg("kayit"); t1 = Time.time; yp.DalgaBaslat(); Olay("kayit_bas", F(Time.time));
            D1Zombi(14f, -1.2f, Kadin(), CAN1); D1Zombi(16f, 1.8f, Izci(), CAN1); D1Zombi(18.5f, -2.8f, Parazit(), CAN1);
        });
        Zamanla(() => t1, 0.5f, () => { Yuru(false, 1f, 0f); BakZombi(D1(0), 'G'); });
        Zamanla(() => t1, 1.15f, () => Dur());
        Zamanla(() => t1, 1.4f, () => AtesSerisi(0, 0, 3, () => D1(0), "GGK"));
        Zamanla(() => t1, 2.0f, () => { if (D1(1) != null && !D1(1).OlduMu) BakZombi(D1(1), 'K'); AtesSerisi(0, 6, 2, () => D1(1), "KK"); });
        Zamanla(() => t1, 2.7f, () => { if (D1(2) != null && !D1(2).OlduMu) BakZombi(D1(2), 'G'); AtesSerisi(0, 6, 2, () => D1(2), "GK"); });
        Zamanla(() => t1, 3.1f, () => { D1Zombi(15f, 3.0f, Izci(), CAN1); D1Zombi(17f, 0.6f, Kadin(), CAN1); D1Zombi(19.5f, -2.0f, Parazit(), CAN1); });
        Zamanla(() => t1, 3.6f, () => { Yuru(false, -0.7f, 0.7f); Bak(anaYaw + 6f, 0f); });
        Zamanla(() => t1, 4.1f, () => { Dur(); if (D1(3) != null) BakZombi(D1(3), 'G'); });
        Zamanla(() => t1, 4.7f, () => AtesSerisi(0, 0, 3, () => D1(3), "GGK"));
        Zamanla(() => t1, 5.4f, () => { if (D1(4) != null && !D1(4).OlduMu) BakZombi(D1(4), 'K'); AtesSerisi(0, 6, 2, () => D1(4), "GK"); });
        Zamanla(() => t1, 6.1f, () => { if (D1(5) != null && !D1(5).OlduMu) BakZombi(D1(5), 'K'); AtesSerisi(0, 6, 2, () => D1(5), "KK"); });
        Zamanla(() => t1, 6.9f, () => Bak(anaYaw, 0f));
        Zamanla(() => t1, 7.2f, () => AtesSerisi(0, 0, 4, () => EnYakinCanli(), "GK"));
        Zamanla(() => t1, 8.6f, () => { Seg("kayit_son"); L($"dalga 1 bitti: {d1Zombiler.Count} zombi, kayit {(Time.time - t1):F1} sn"); });
        Sonra(5, () => { Seg("kayit_bekle"); Dur(); Bak(anaYaw, 0f); Yavas(ArgF("-tcBekleHiz", 10f)); });
        Sonra((int)ArgF("-tcBekleKare", 165f), () => { Yavas(1f); L($"bekleme bitti: kayit {(Time.time - t1):F1} sn"); });
        Sonra(5, () =>
        {
            Seg("kart2"); Temizle(); Dur(); Bak(anaYaw, 0f); HudSeviye(1, true);
            Cagir(gm, "LoadStage", 1, 2.5f, true); gm.StopAllCoroutines();
            kayit1 = Kayit0();
            L("dalga 2: " + yp.SonOzet + " | kayit " + (kayit1 != null ? kayit1.kareler.Count + " kare, " + kayit1.atislar.Count + " atis, " + kayit1.Sure.ToString("F1") + " sn" : "YOK"));
        });
        // A) dusuk aci dogus: kamera on-sagda 8 m, yere yakin, dar aci; yanki dogar ve kameraya dogru yurur (agir cekim)
        Sonra(110, () =>
        {
            Seg("dusuk_hazir"); HudSeviye(0); SilahGorunur(false);
            Sinema(true);
            Vector3 g = Navda(P0 + ileri * ArgF("-tcDusukOn", 8.2f) + sag * ArgF("-tcDusukYan", 2.4f));
            Dolly(g, g - ileri * 0.5f, 6f); KameraYukseklik(0.5f); Fov(ArgF("-tcDusukFov", 27f));
            BakNokta(() => P0 + Vector3.up * 1.05f);
            L($"dusuk yeri {g} P0 uzak {Vector3.Distance(g, P0):F1}");
        });
        Sonra(20, () => Oynat("dusuk", true));
        Zamanla(() => t2, 0.9f, () => Yavas(1f));
        Zamanla(() => t2, 1.2f, () => BakNokta(() => yanki != null ? yanki.transform.position + Vector3.up * 1.1f : P0 + Vector3.up));
        Zamanla(() => t2, 5.5f, () => L("dusuk bitti: " + YankiDurum()));
        // B) tele yakin: kamera arka-sagda 8 m, dar aci, yankinin ust govdesi ve namlu alevleri; dolly ileri
        Sonra(5, () =>
        {
            Seg("teleyakin_hazir"); Temizle(); YankiKaldir();
            Vector3 g = Navda(P0 - ileri * ArgF("-tcTeleArka", 7.6f) + sag * ArgF("-tcTeleYan", 3.0f));
            Dolly(g, g + ileri * 1.2f, 10f); KameraYukseklik(1.45f); Fov(ArgF("-tcTeleYakinFov", 23f));
            BakNokta(() => P0 + ileri * 1f + Vector3.up * 1.2f);
            L($"tele yakin yeri {g}");
        });
        Sonra(20, () => Oynat("teleyakin", false));
        Zamanla(() => t2, 0.2f, () => BakNokta(() => yanki != null ? Vector3.Lerp(yanki.transform.position + Vector3.up * 1.3f, P0 + ileri * 12f + Vector3.up * 1.2f, 0.2f) : P0 + ileri * 8f));
        Zamanla(() => t2, 9.5f, () => { Seg("son"); Sinema(false); L("yanki8 bitti: " + YankiDurum()); });
    }

    // ------------------------------------------------------------ boss8: Sehir, oyunun kendi boss sinematigi (yeni soz), sonra yuz yakin plani
    static void Boss8Plani()
    {
        baslangic = fpc.transform.position;
        anaYaw = 0f;
        Bak(anaYaw, 0f);
        Hud(true);
        pitchEnAz = -8f; pitchEnCok = 14f;
        savunmaKoru = true;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        Yaz(gm, "currentStageIndex", son);
        gm.StopAllCoroutines();
        Sonra(10, () =>
        {
            Seg("hazirlik");
            SilahSec(0); SarjorDoldur(0);
            for (int i = 0; i < 6; i++) ZombiKoy(24f + i * 5f, -5f + i * 2f, Karisik(i), anaYaw);
            Bak(anaYaw + 6f, 2f);
        });
        Sonra(40, () =>
        {
            Seg("boss_dogdu");
            Cagir(gm, "DusmanOlustur", gm.Stages[son].bossPrefab);
            izlenenBoss = Dusman.Hepsi.FirstOrDefault(d => d != null && d.GetComponent<BossZombi>() != null);
            L("boss " + (izlenenBoss != null ? izlenenBoss.transform.position.ToString("F1") : "YOK"));
            Bak(anaYaw, 2f);
        });
        Kosulla(5, () => BossGirisi.Oynuyor, () => { Seg("basla"); L("sinematik: " + (BossGirisi.Aktif != null ? BossGirisi.Aktif.Rapor : "-")); });
        Kosulla(5, () => !BossGirisi.Oynuyor, () => { Seg("devir"); if (izlenenBoss != null) BakNesne(izlenenBoss.transform, 2.6f); });
        Sonra(50, () => { });
        // yuz: boss durur, kamera yuzunun onunde alcak aci; kukreme hemen
        Sonra(5, () =>
        {
            Seg("yuz");
            BossGirisi.BatchtaOyna = false;
            var b = izlenenBoss;
            if (b == null) { L("boss yok"); return; }
            Temizle_Bossuz(b);
            b.Durdur(true);
            Hud(false); SilahGorunur(false);
            Sinema(true);
            Vector3 kafa = Nokta(b, 'K');
            Vector3 one = b.transform.forward; one.y = 0f; one.Normalize();
            Vector3 g = ZeminY(kafa + one * ArgF("-tcYuzUzak", 3.0f));
            Dolly(g + one * 0.5f, g, 5f);
            KameraYukseklik(Mathf.Max(0.4f, kafa.y - g.y - 0.5f));
            Fov(ArgF("-tcYuzFov", 30f));
            BakZombi(b, 'K');
            var kk = b.GetComponent<BossKukremesi>();
            if (kk != null) { kk.Zamanla(0.6f); Olay("kukreme_istek"); }
            L($"yuz: kafa {kafa} kamera {g} uzak {Vector3.Distance(g, kafa):F1}");
        });
        Sonra(150, () => { Seg("son"); Sinema(false); L("boss8 bitti"); });
    }

    static void Temizle_Bossuz(Dusman b)
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && d != b) Object.Destroy(d.gameObject);
    }
}
'''
# sinifin son kapanis ayracini yeni kodla degistir
i = s.rstrip().rfind("}")
s = s[:i] + YENI.lstrip("\n")
io.open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
print("TanitimCek8.cs yazildi:", s.count("\n"), "satir")
