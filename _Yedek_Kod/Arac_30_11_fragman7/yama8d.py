# -*- coding: utf-8 -*-
# sniper8 modu (kullanici: "sniper silahiyla ilgili ufak bir kisim"): HUD TAM (durbun cercevesi gorunsun; his8'de HUD seviye 1 durbunu gizliyordu),
# lamba altindaki uzak hedefler, durbunde nefes, kafa atisi agir cekimde, surgu, ikinci / ucuncu hedef. python yama8d.py
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "TanitimCek8.cs")
raw = io.open(p, "rb").read(); bom = raw.startswith(b"\xef\xbb\xbf"); s = raw.decode("utf-8-sig")


def degis(a, b):
    global s
    assert s.count(a) == 1, (a[:60], s.count(a))
    s = s.replace(a, b)


degis('|| mod == "boss8" || mod == "his8";', '|| mod == "boss8" || mod == "his8" || mod == "sniper8";')
degis('        else if (mod == "his8") His8Plani();', '        else if (mod == "his8") His8Plani();\n        else if (mod == "sniper8") Sniper8Plani();')
YENI = r'''
    // ------------------------------------------------------------ sniper8: durbun (HUD tam), uzak kafa atislari agir cekimde
    static void Sniper8Plani()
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
        HudSeviye(2, false, panel: true);
        pitchEnAz = -20f; pitchEnCok = 16f;
        Sonra(10, () => { Seg("hazir"); SilahSec(3); SarjorDoldur(3); });
        Sonra(15, () =>
        {
            Seg("sniper");
            z1 = ZombiKoy(ArgF("-tcSnUzak", 22f), 0.8f, Polis(), anaYaw); z2 = ZombiKoy(27f, -2.0f, Kadin(), anaYaw); z3 = ZombiKoy(31f, 1.6f, Parazit(), anaYaw);
            BakZombi(z1, 'K');
        });
        Kosulla(10, () => !SilahDegistirme.Suruyor, () => { Sniper.TestNisan = true; BakZombi(z1, 'K'); Olay("durbun", "ac"); });
        Sonra(36, () => Yavas(0.3f));
        Sonra(6, () => Ates(3, z1, 'K'));
        Sonra(24, () => Yavas(1f));
        Sonra(8, () => { if (z2 != null && !z2.OlduMu) BakZombi(z2, 'K'); });
        Sonra(34, () => Ates(3, z2 != null && !z2.OlduMu ? z2 : EnYakinCanli(), 'K'));
        Sonra(8, () => { if (z3 != null && !z3.OlduMu) BakZombi(z3, 'K'); });
        Sonra(30, () => Yavas(0.3f));
        Sonra(6, () => Ates(3, z3 != null && !z3.OlduMu ? z3 : EnYakinCanli(), 'K'));
        Sonra(24, () => Yavas(1f));
        Sonra(20, () => { Sniper.TestNisan = false; Seg("son"); L("sniper8 bitti"); });
    }
}
'''
i = s.rstrip().rfind("}")
s = s[:i] + YENI.lstrip("\n")
io.open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
print("sniper8 eklendi")
