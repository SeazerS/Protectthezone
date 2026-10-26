# enes_baba animasyonlari. enes_baba.py bunu exec ile calistirir; su global
# isimleri kullanir: bpy, math, arm (iskelet objesi), KEMIKLER.

# ---------------------------------------------------------------- animasyonlar

# Kural: her kemikte +X donusu = kemigin ucu ONE dogru (roll boyle ayarlandi).
# Diz bukulmesi -X, dirsek bukulmesi +X, cene acilmasi +X.
# Kolu yana kaldirmak: sol +Z, sag -Z.
TABAN = {  # kambur durus
    "Spine": (8, 0, 0), "Chest": (6, 0, 0), "Neck": (-10, 0, 0), "Head": (-12, 0, 0),
    "UpperArm.L": (0, 0, 6), "UpperArm.R": (0, 0, -6),
    "Forearm.L": (22, 0, 0), "Forearm.R": (22, 0, 0),
}

def topla(*pozlar):
    sonuc = {}
    for poz in pozlar:
        for k, r in poz.items():
            o = sonuc.get(k, (0, 0, 0))
            sonuc[k] = (o[0] + r[0], o[1] + r[1], o[2] + r[2])
    return sonuc

KOK_KONUM = "_kok_konum"   # poz sozlugunde ozel anahtar: kok kemigi yer degistirmesi
KOK_DONUS = "_kok_donus"   # (kok yerel ekseni: Y = yukari, Z = ileri)

def aksiyon_yap(ad, anahtarlar):
    """anahtarlar: {kare: {kemik: (x,y,z derece)}} - TABAN pozun ustune eklenir.
    Her karede TUM kemikler anahtarlanir: boylece klipler birbirinden poz sizdirmaz."""
    act = bpy.data.actions.new(ad)
    act.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = act
    kareler = sorted(anahtarlar.keys())
    for kare in kareler:
        poz = topla(TABAN, {k: v for k, v in anahtarlar[kare].items() if not k.startswith("_")})
        for kemik in KEMIKLER.keys():
            pb = arm.pose.bones[kemik]
            pb.rotation_mode = "XYZ"
            r = poz.get(kemik, (0, 0, 0))
            konum = (0, 0, 0)
            if kemik == "Root":
                konum = anahtarlar[kare].get(KOK_KONUM, (0, 0, 0))
                r = anahtarlar[kare].get(KOK_DONUS, (0, 0, 0))
            pb.rotation_euler = [math.radians(a) for a in r]
            pb.location = konum
            pb.keyframe_insert("rotation_euler", frame=kare)
            pb.keyframe_insert("location", frame=kare)
    act.use_frame_range = True
    act.frame_start = kareler[0]
    act.frame_end = kareler[-1]
    return act

def karistir(a, b, t):
    """Iki pozun t oraninda karisimi (ara kare uretmek icin)."""
    sonuc = {}
    for k in set(a) | set(b):
        if k.startswith("_"):
            va, vb = a.get(k, (0, 0, 0)), b.get(k, (0, 0, 0))
        else:
            va, vb = a.get(k, (0, 0, 0)), b.get(k, (0, 0, 0))
        sonuc[k] = tuple(x + (y - x) * t for x, y in zip(va, vb))
    return sonuc

def sallanti(poz, kare, genlik=1.0):
    """Poz tutulurken kasilma/titreme - donuk durmasin diye."""
    s = math.sin(kare * 1.7) * genlik
    c = math.cos(kare * 2.3) * genlik
    return topla(poz, {"Chest": (s, c, 0), "Head": (-c, s * 2, 0), "Jaw": (abs(s) * 2, 0, 0),
                       "Forearm.L": (c, 0, 0), "Forearm.R": (-c, 0, 0)})

# ================================================================ YURUME
# 36 kare dongu (1.2 sn). Agir, sallanan dev yuruyusu: her adimda govde
# basan ayagin ustune yikilir, gogus ve omuzlar gecikmeli sallanir, cene
# soluk alip verir, kafa etrafi kollar.
def yurume_pozu(faz):
    w = 2 * math.pi * faz
    a = math.cos(w)
    sol_salinim = max(0.0, math.sin(w))   # sol ayak havada one gidiyor
    sag_salinim = max(0.0, -math.sin(w))
    darbe = max(0.0, math.cos(2 * w)) ** 4  # her ayak basisinda kisa sarsinti
    return {
        "Thigh.L": (24 * a, 0, 2), "Thigh.R": (-24 * a, 0, -2),
        "Shin.L": (-8 - 46 * sol_salinim ** 1.5, 0, 0), "Shin.R": (-8 - 46 * sag_salinim ** 1.5, 0, 0),
        "Foot.L": (-10 * a + 14 * sol_salinim, 0, 0), "Foot.R": (10 * a + 14 * sag_salinim, 0, 0),
        "Hips": (2 * darbe, 8 * a, 5 * a),
        "Spine": (3 * darbe, -3 * a, -3 * a),
        "Chest": (2 * darbe, -8 * math.cos(w - 0.4), -3 * a),
        "Shoulder.L": (0, 0, 4 * math.cos(w - 0.6)), "Shoulder.R": (0, 0, 4 * math.cos(w - 0.6)),
        "UpperArm.L": (-20 * math.cos(w - 0.3), 0, 3), "UpperArm.R": (20 * math.cos(w - 0.3), 0, -3),
        "Forearm.L": (-8 * math.cos(w - 0.6), 0, 0), "Forearm.R": (8 * math.cos(w - 0.6), 0, 0),
        "Hand.L": (-10 * math.cos(w - 0.9), 0, 0), "Hand.R": (10 * math.cos(w - 0.9), 0, 0),
        "Neck": (-3 * darbe, 0, 0),
        "Head": (4 * math.cos(2 * w + 0.5), 6 * math.sin(w * 0.5) ** 2 * (1 if faz < 0.5 else -1), 0),
        "Jaw": (5 + 4 * math.sin(w), 0, 0),
        KOK_KONUM: (0, -0.055 + 0.07 * (1 - abs(math.cos(w))) - 0.02 * darbe, 0),
    }

yurume = {}
for i in range(0, 37, 2):
    yurume[i + 1] = yurume_pozu(i / 36)
aksiyon_yap("Walk", yurume)

# ================================================================ KOSU
# 24 kare dongu (0.8 sn) - ofke modu. One egik, buyuk adimlar, kollar
# goril gibi genis sallanir, yere basista butun govde coker.
def kosu_pozu(faz):
    w = 2 * math.pi * faz
    a = math.cos(w)
    sol = max(0.0, math.sin(w))
    sag = max(0.0, -math.sin(w))
    darbe = max(0.0, math.cos(2 * w)) ** 3
    return {
        "Spine": (16 + 4 * darbe, -4 * a, 0), "Chest": (8 + 3 * darbe, -10 * math.cos(w - 0.4), 0),
        "Neck": (-14, 0, 0), "Head": (-14 + 4 * darbe, 4 * a, 0), "Jaw": (14 + 6 * math.sin(2 * w), 0, 0),
        "Hips": (6, 12 * a, 6 * a),
        "Thigh.L": (12 + 34 * a, 0, 3), "Thigh.R": (12 - 34 * a, 0, -3),
        "Shin.L": (-14 - 72 * sol ** 1.3, 0, 0), "Shin.R": (-14 - 72 * sag ** 1.3, 0, 0),
        "Foot.L": (-14 * a + 20 * sol, 0, 0), "Foot.R": (14 * a + 20 * sag, 0, 0),
        "Shoulder.L": (0, 0, 6 * math.cos(w - 0.5)), "Shoulder.R": (0, 0, 6 * math.cos(w - 0.5)),
        "UpperArm.L": (-38 * math.cos(w - 0.25), 0, 10), "UpperArm.R": (38 * math.cos(w - 0.25), 0, -10),
        "Forearm.L": (30 - 18 * math.cos(w - 0.5), 0, 0), "Forearm.R": (30 + 18 * math.cos(w - 0.5), 0, 0),
        "Hand.L": (10, 0, 0), "Hand.R": (10, 0, 0),
        KOK_KONUM: (0, -0.10 + 0.10 * (1 - abs(math.cos(w))) - 0.04 * darbe, 0),
    }

kosu = {}
for i in range(0, 25, 2):
    kosu[i + 1] = kosu_pozu(i / 24)
aksiyon_yap("Run", kosu)

# ================================================================ KUKREME (ofke)
# 66 kare. Cokup guc toplar -> patlar gibi acilir, kafasini sallayarak
# kukrer -> iki kez gogsune vurur -> hirsla one egilir. Sonunda
# CiglikBitti eventi (Unity tarafinda ekleniyor) kosuyu baslatir.
cokus = {"Spine": (24, 0, 0), "Chest": (14, 0, 0), "Head": (6, 0, 0),
         "UpperArm.L": (25, 0, -4), "UpperArm.R": (25, 0, 4), "Forearm.L": (55, 0, 0), "Forearm.R": (55, 0, 0),
         "Hand.L": (25, 0, 0), "Hand.R": (25, 0, 0),
         "Thigh.L": (30, 0, 5), "Thigh.R": (30, 0, -5), "Shin.L": (-50, 0, 0), "Shin.R": (-50, 0, 0),
         "Foot.L": (18, 0, 0), "Foot.R": (18, 0, 0), KOK_KONUM: (0, -0.16, 0)}
acik = {"Spine": (-16, 0, 0), "Chest": (-14, 0, 0), "Neck": (-10, 0, 0), "Head": (-24, 0, 0), "Jaw": (36, 0, 0),
        "Shoulder.L": (0, 0, 10), "Shoulder.R": (0, 0, -10),
        "UpperArm.L": (10, 0, 58), "UpperArm.R": (10, 0, -58), "Forearm.L": (38, 0, 0), "Forearm.R": (38, 0, 0),
        "Hand.L": (22, 0, 0), "Hand.R": (22, 0, 0), "Thigh.L": (8, 0, 6), "Thigh.R": (8, 0, -6),
        "Shin.L": (-14, 0, 0), "Shin.R": (-14, 0, 0), KOK_KONUM: (0, -0.03, 0)}
vurus = topla(acik, {"UpperArm.L": (30, 0, -50), "UpperArm.R": (30, 0, 50), "Forearm.L": (78, 0, 0),
                     "Forearm.R": (78, 0, 0), "Spine": (16, 0, 0), "Chest": (6, 0, 0), "Jaw": (-24, 0, 0),
                     "Head": (12, 0, 0)})
hirs = {"Spine": (20, 0, 0), "Chest": (10, 0, 0), "Neck": (-16, 0, 0), "Head": (-10, 0, 0), "Jaw": (20, 0, 0),
        "UpperArm.L": (-10, 0, 18), "UpperArm.R": (-10, 0, -18), "Forearm.L": (40, 0, 0), "Forearm.R": (40, 0, 0),
        "Thigh.L": (20, 0, 4), "Thigh.R": (14, 0, -4), "Shin.L": (-30, 0, 0), "Shin.R": (-24, 0, 0),
        KOK_KONUM: (0, -0.08, 0)}
roar = {1: {}, 8: cokus, 12: cokus, 16: acik}
for k in range(18, 37, 2):           # kukrerken kafa sallama + titreme
    roar[k] = sallanti(topla(acik, {"Head": (0, 10 * math.sin(k * 0.9), 0)}), k, 2.5)
roar.update({39: vurus, 42: acik, 45: vurus, 48: acik, 56: hirs, 66: hirs})
aksiyon_yap("Roar", roar)

# ================================================================ GIRIS
# 84 kare (2.8 sn). Sahneye ilk girdiginde: yumruklarini basinin ustune
# kaldirir, yere vurur, dogrulup kukrer. O sirada yurumez (BossZombi durdurur).
kaldir = {"Spine": (-12, 0, 0), "Chest": (-10, 0, 0), "Head": (-20, 0, 0), "Jaw": (16, 0, 0),
          "UpperArm.L": (150, 0, 12), "UpperArm.R": (150, 0, -12), "Forearm.L": (35, 0, 0), "Forearm.R": (35, 0, 0),
          "Hand.L": (-10, 0, 0), "Hand.R": (-10, 0, 0),
          "Thigh.L": (4, 0, 6), "Thigh.R": (4, 0, -6), KOK_KONUM: (0, 0.03, 0)}
yere_vur = {"Spine": (40, 0, 0), "Chest": (20, 0, 0), "Neck": (-20, 0, 0), "Head": (-10, 0, 0), "Jaw": (24, 0, 0),
            "UpperArm.L": (70, 0, 8), "UpperArm.R": (70, 0, -8), "Forearm.L": (10, 0, 0), "Forearm.R": (10, 0, 0),
            "Hand.L": (30, 0, 0), "Hand.R": (30, 0, 0),
            "Thigh.L": (45, 0, 10), "Thigh.R": (45, 0, -10), "Shin.L": (-70, 0, 0), "Shin.R": (-70, 0, 0),
            "Foot.L": (25, 0, 0), "Foot.R": (25, 0, 0), KOK_KONUM: (0, -0.30, 0)}
giris = {1: {}, 14: kaldir, 18: topla(kaldir, {"UpperArm.L": (8, 0, 0), "UpperArm.R": (8, 0, 0)}),
         22: yere_vur, 25: topla(yere_vur, {KOK_KONUM: (0, 0.04, 0), "Spine": (-3, 0, 0)}), 30: yere_vur,
         40: cokus, 48: acik}
for k in range(50, 69, 2):
    giris[k] = sallanti(topla(acik, {"Head": (0, 8 * math.sin(k * 0.8), 0)}), k, 2.0)
giris.update({76: karistir(acik, {}, 0.6), 84: {}})
aksiyon_yap("Intro", giris)

# ================================================================ SALDIRI
# 48 kare dongu (1.6 sn). Savunma noktasini iki yumrukla doven tokmak
# vurusu. Vurus ani kare 22 - Unity'de SaldiriVurusu eventi o ana konuyor.
hazirlik = {"Spine": (-14, 0, 0), "Chest": (-12, 0, 0), "Neck": (-6, 0, 0), "Head": (-18, 0, 0), "Jaw": (22, 0, 0),
            "UpperArm.L": (160, 0, 10), "UpperArm.R": (160, 0, -10), "Forearm.L": (45, 0, 0), "Forearm.R": (45, 0, 0),
            "Hand.L": (-15, 0, 0), "Hand.R": (-15, 0, 0),
            "Thigh.L": (10, 0, 8), "Thigh.R": (-6, 0, -8), "Shin.L": (-12, 0, 0), "Shin.R": (-8, 0, 0),
            KOK_KONUM: (0, 0.02, 0)}
darbe_an = {"Spine": (38, 0, 0), "Chest": (22, 0, 0), "Neck": (-18, 0, 0), "Head": (-6, 0, 0), "Jaw": (30, 0, 0),
            "UpperArm.L": (78, 0, 6), "UpperArm.R": (78, 0, -6), "Forearm.L": (8, 0, 0), "Forearm.R": (8, 0, 0),
            "Hand.L": (25, 0, 0), "Hand.R": (25, 0, 0),
            "Thigh.L": (30, 0, 8), "Thigh.R": (14, 0, -8), "Shin.L": (-48, 0, 0), "Shin.R": (-30, 0, 0),
            "Foot.L": (16, 0, 0), "Foot.R": (12, 0, 0), KOK_KONUM: (0, -0.18, 0)}
toparlan = karistir(darbe_an, {}, 0.5)
aksiyon_yap("Attack", {1: {}, 10: karistir({}, hazirlik, 0.7), 16: hazirlik, 18: hazirlik, 22: darbe_an,
                       24: topla(darbe_an, {KOK_KONUM: (0, 0.03, 0), "Chest": (-3, 0, 0)}), 28: darbe_an,
                       38: toparlan, 49: {}})

# ================================================================ DARBE
# 18 kare. Agir bir isabet aldiginda ust govde geri savrulur. Unity'de ust
# govde katmaninda (maskeli) oynatiliyor, bacaklar yurumeye devam ediyor.
savrul = {"Spine": (-14, 0, 6), "Chest": (-12, 8, 0), "Neck": (8, 0, 0), "Head": (16, -12, 0), "Jaw": (20, 0, 0),
          "UpperArm.L": (-20, 0, 25), "UpperArm.R": (-12, 0, -30), "Forearm.L": (20, 0, 0), "Forearm.R": (30, 0, 0)}
aksiyon_yap("Flinch", {1: {}, 4: savrul, 7: karistir(savrul, {}, 0.3), 12: karistir(savrul, {}, 0.8), 18: {}})

# ================================================================ OLUM
# 66 kare. Geri sendeler, dizleri coker, bir an kollarina dayanip
# kalkmaya calisir, yuzustu yikilir; son bir kol seyirmesi.
sendele = {"Spine": (-16, 0, 4), "Chest": (-12, 6, 0), "Head": (-26, 10, 0), "Jaw": (34, 0, 0),
           "UpperArm.L": (-15, 0, 35), "UpperArm.R": (5, 0, -40), "Forearm.L": (30, 0, 0), "Forearm.R": (45, 0, 0),
           "Thigh.L": (-12, 0, 6), "Thigh.R": (14, 0, -4), "Shin.L": (-10, 0, 0), "Shin.R": (-28, 0, 0),
           KOK_KONUM: (0, -0.02, -0.12)}
cokme = {"Thigh.L": (45, 0, 0), "Thigh.R": (35, 0, 0), "Shin.L": (-75, 0, 0), "Shin.R": (-65, 0, 0),
         "Foot.L": (20, 0, 0), "Foot.R": (16, 0, 0),
         "Spine": (20, 0, 0), "Head": (12, 0, 0), "Jaw": (18, 0, 0),
         "UpperArm.L": (-10, 0, 12), "UpperArm.R": (-10, 0, -12), KOK_KONUM: (0, -0.32, -0.05)}
dayan = topla(cokme, {"Spine": (14, 0, 0), "UpperArm.L": (55, 0, 0), "UpperArm.R": (55, 0, 0),
                      "Forearm.L": (-15, 0, 0), "Forearm.R": (-15, 0, 0), "Head": (-20, 0, 0),
                      KOK_KONUM: (0, -0.02, 0.05), KOK_DONUS: (22, 0, 0)})
dusus = {"Thigh.L": (20, 0, 0), "Thigh.R": (12, 0, 0), "Shin.L": (-30, 0, 0), "Shin.R": (-20, 0, 0),
         "Spine": (6, 0, 0), "Neck": (-25, 0, 0), "Head": (-20, 0, 18), "Jaw": (25, 0, 0),
         "UpperArm.L": (70, 0, 35), "UpperArm.R": (95, 0, -20), "Forearm.L": (-15, 0, 0), "Forearm.R": (10, 0, 0),
         # Yatarken gogus kalinligi kadar yukarida kalmali, yoksa govde zemine gomulur.
         KOK_KONUM: (0, 0.40, 0.1), KOK_DONUS: (84, 0, 0)}
seyirme = topla(dusus, {"UpperArm.R": (-12, 0, 6), "Forearm.R": (25, 0, 0), "Hand.R": (30, 0, 0)})
aksiyon_yap("Death", {
    1: {}, 7: sendele, 12: sendele, 20: cokme, 26: dayan, 30: dayan,
    40: dusus,
    43: topla(dusus, {KOK_KONUM: (0, 0.06, 0), KOK_DONUS: (-5, 0, 0)}),
    46: dusus, 54: seyirme, 58: dusus, 66: dusus})

