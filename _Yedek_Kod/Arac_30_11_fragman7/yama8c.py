# -*- coding: utf-8 -*-
# his8 modu (30.11 aksam, kullanici: "mekanikleri, vuruslari, hissiyati on plana koy; baltayi daha islevsel kullan"): Karantina gece, HUD geri
# bildirimi ACIK (hasar sayilari, KAFADAN, seri vurgusu), zombiler yakin, her silahin vurus ani agir cekimde: keles (govde -> kafa, kosucu kafadan),
# pompali cift namlu (4.8 m'de ucar), magnum uc kafa (sonuncusu agir cekim), balta (agir kafa kesme agir cekimde, hafif seri, tekrar agir), sniper
# durbun, seri (5 zombi, CIFTE / UCLU). python yama8c.py
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "TanitimCek8.cs")
raw = io.open(p, "rb").read(); bom = raw.startswith(b"\xef\xbb\xbf"); s = raw.decode("utf-8-sig")


def degis(a, b):
    global s
    assert s.count(a) == 1, (a[:60], s.count(a))
    s = s.replace(a, b)


degis('            || mod == "sinema8" || mod == "yanki8" || mod == "boss8";', '            || mod == "sinema8" || mod == "yanki8" || mod == "boss8" || mod == "his8";')
degis('        else if (mod == "boss8") Boss8Plani();', '        else if (mod == "boss8") Boss8Plani();\n        else if (mod == "his8") His8Plani();')
YENI = r'''
    // ------------------------------------------------------------ his8: silah / vurus hissiyati (HUD geri bildirimi acik, zombiler yakin, vurus ani agir cekim)
    static void His8Plani()
    {
        Gece(); OrtamErtele();
        var fa = Alan(typeof(GameManager), "yankiAnlatimi"); if (fa != null) fa.SetValue(gm, null);
        Yaz(gm, "ilkDuyuru", false);
        savunmaKoru = true; hudSade = true;
        DestekKapat(); KutulariKaldir();
        baslangic = fpc.transform.position;
        anaYaw = AcikYaw(20f);
        if (Arg("-tcYaw") != null) anaYaw = ArgF("-tcYaw", anaYaw);
        P0 = Navda(baslangic + IleriYaw(anaYaw) * ArgF("-tcPay", 2f));
        Isinla(P0); fpc.transform.rotation = Quaternion.Euler(0f, anaYaw, 0f); Bak(anaYaw, 0f);
        // hasar sayilari, KAFADAN etiketleri ve seri vurgusu gorunur; yanki paneli gizli
        HudSeviye(1, false, panel: true);
        pitchEnAz = -22f; pitchEnCok = 16f;
        Fener(true);
        // 1) keles: yakin kalabalik, govde -> kafa; kosucu kafadan, son olum agir cekim
        Sonra(10, () =>
        {
            Seg("keles"); SilahSec(0); SarjorDoldur(0);
            z1 = ZombiKoy(8f, -1.2f, Polis(), anaYaw); z2 = ZombiKoy(10f, 1.5f, Kadin(), anaYaw); z3 = ZombiKoy(14f, 0.2f, Parazit(), anaYaw); z4 = ZombiKoy(15f, -2.4f, Izci(), anaYaw);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'G'));
        AtesSerisi(0, 12, 5, () => z1, "GGKKK", 4);
        Sonra(6, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'G'); });
        AtesSerisi(0, 8, 5, () => z2, "GKKKK", 4);
        Sonra(6, () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'K'); });
        AtesSerisi(0, 8, 3, () => z3, "KKK", 4);
        Sonra(2, () => Yavas(0.3f));
        AtesSerisi(0, 4, 2, () => z3, "KK", 6);
        Sonra(20, () => Yavas(1f));
        AtesSerisi(0, 6, 6, () => z4, "GGKKKK", 4);
        // 2) pompali cift namlu: 4.8 m'de iki namlu, agir cekimde ucar
        Sonra(20, () => { Seg("pompali"); Temizle(); Bak(anaYaw, 0f); SilahSec(1); SarjorDoldur(1); });
        Sonra(15, () => { z1 = ZombiKoy(7.5f, -0.2f, Polis(), anaYaw); z2 = ZombiKoy(9.5f, 1.3f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => BakZombi(z1, 'B'));
        Kosulla(5, EnFazla(() => z1 == null || Uzak(z1) < 4.8f, 150), () => { Yaz(Silah(1), "ciftIstek", true); Ates(1, z1, 'B'); Olay("cift", ""); Yavas(0.2f); });
        Sonra(70, () => Yavas(1f));
        Sonra(5, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'B'); });
        Kosulla(5, EnFazla(() => z2 == null || z2.OlduMu || Uzak(z2) < 5.2f, 120), () => Ates(1, z2, 'B'));
        Sonra(14, () => Ates(1, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'B'));
        // 3) magnum: uc hizli kafa, sonuncusu agir cekim
        Sonra(25, () => { Seg("magnum"); Temizle(); Bak(anaYaw, 0f); SilahSec(2); SarjorDoldur(2); });
        Sonra(15, () => { z1 = ZombiKoy(6f, -1.4f, Izci(), anaYaw); z2 = ZombiKoy(8f, 1.0f, Polis(), anaYaw); z3 = ZombiKoy(10f, -0.2f, Kadin(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Magnum.TestNisan = true; BakZombi(z1, 'K'); });
        Sonra(18, () => Ates(2, z1, 'K'));
        Sonra(5, () => { if (z2 != null) BakZombi(z2, 'K'); });
        Sonra(9, () => Ates(2, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(5, () => { if (z3 != null) BakZombi(z3, 'K'); });
        Sonra(8, () => Yavas(0.3f));
        Sonra(10, () => Ates(2, z3 != null && !z3.OlduMu ? z3 : EnYakinCanli(), 'K'));
        Sonra(30, () => { Yavas(1f); Magnum.TestNisan = false; });
        // 4) balta: agir kafa kesme (agir cekim), iki hafif, tekrar agir (agir cekim)
        Sonra(15, () => { Seg("balta"); Temizle(); Bak(anaYaw, 0f); SilahSec(4); });
        Sonra(15, () => { z1 = ZombiKoy(5f, 0.15f, Polis(), anaYaw); });
        Kosulla(10, () => !SilahDegistirme.Suruyor && gm.Balta != null && gm.Balta.silahAktif, () => BakZombi(z1, 'B'));
        Kosulla(5, EnFazla(() => z1 == null || Uzak(z1) < 2.3f || GozMesafe(z1) < 2.5f, 90), () => { L("balta agir 1: uzak " + Uzak(z1).ToString("F2")); BakSabitle(); Durdur(z1); Istek(true); });
        Kosulla(1, EnFazla(() => gm.Balta.Savuruyor, 30), () => Yavas(0.25f));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Yavas(1f));
        Sonra(8, () => { z2 = ZombiKoy(4.2f, -0.4f, Kadin(), anaYaw); z3 = ZombiKoy(5.8f, 1.1f, Izci(), anaYaw); BakZombi(z2, 'B'); });
        Kosulla(5, EnFazla(() => z2 == null || Uzak(z2) < 2.2f || GozMesafe(z2) < 2.4f, 90), () => { BakSabitle(); Durdur(z2); Istek(false); });
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Istek(false));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'B'); });
        Kosulla(5, EnFazla(() => z3 == null || z3.OlduMu || Uzak(z3) < 2.3f || GozMesafe(z3) < 2.5f, 90), () => { L("balta agir 2"); BakSabitle(); Durdur(z3); Istek(true); });
        Kosulla(1, EnFazla(() => gm.Balta.Savuruyor, 30), () => Yavas(0.3f));
        Kosulla(5, EnFazla(() => !gm.Balta.Savuruyor, 60), () => Yavas(1f));
        Sonra(10, () => { });
        // 5) sniper: durbun, uzak kafa
        Sonra(10, () => { Seg("sniper"); Temizle(); Bak(anaYaw, 0f); SilahSec(3); SarjorDoldur(3); });
        Sonra(15, () => { z1 = ZombiKoy(24f, 0.6f, Polis(), anaYaw); z2 = ZombiKoy(30f, -1.8f, Kadin(), anaYaw); BakZombi(z1, 'K'); });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakZombi(z1, 'K'); });
        Sonra(34, () => Ates(3, z1, 'K'));
        Sonra(8, () => { if (z2 != null) BakZombi(z2, 'K'); });
        Sonra(30, () => Ates(3, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(20, () => { Sniper.TestNisan = false; });
        // 6) seri: bes zombi yakinda, kelesle hizli: CIFTE / UCLU vurgusu
        Sonra(10, () =>
        {
            Seg("seri"); Temizle(); SilahSec(0); SarjorDoldur(0); Bak(anaYaw, 0f);
            for (int i = 0; i < 5; i++) ZombiKoy(7f + i * 1.6f, -2.5f + i * 1.3f, Sivil(i), anaYaw, 40f);
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { });
        AtesSerisi(0, 5, 14, () => EnYakinCanli(), "KGK", 3);
        Sonra(30, () => { Seg("son"); L("his8 bitti"); });
    }
}
'''
i = s.rstrip().rfind("}")
s = s[:i] + YENI.lstrip("\n")
io.open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
print("his8 eklendi")
