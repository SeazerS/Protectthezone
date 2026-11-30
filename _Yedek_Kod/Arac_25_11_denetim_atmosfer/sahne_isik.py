# Sahne YAML'inda isiklar: tur, golge, menzil, yogunluk, aktiflik; yansima problari; partikul sistemleri sayisi
import re, sys, collections
for yol in sys.argv[1:]:
    txt = open(yol, encoding="utf-8", errors="ignore").read()
    bloklar = re.split(r"\n--- !u!", txt)
    go_aktif = {}
    for b in bloklar:
        m = re.match(r"1 &(\d+)", b)
        if m:
            a = re.search(r"m_IsActive: (\d)", b)
            ad = re.search(r"m_Name: (.*)", b)
            go_aktif[m.group(1)] = (a.group(1) == "1" if a else True, ad.group(1).strip() if ad else "?")
    isiklar = []
    say = collections.Counter()
    for b in bloklar:
        if b.startswith("108 &"):
            mg = re.search(r"m_GameObject: \{fileID: (\d+)\}", b)
            if not mg or "m_Type" not in b:
                say["isik_prefab_ici"] += 1
                continue
            go = mg.group(1)
            tur = int(re.search(r"m_Type: (\d)", b).group(1))
            golge = int(re.search(r"m_Shadows:\s*\n\s*m_Type: (\d)", b).group(1))
            ac = re.search(r"m_Enabled: (\d)", b).group(1) == "1"
            men = float(re.search(r"m_Range: ([\d.e-]+)", b).group(1))
            yog = float(re.search(r"m_Intensity: ([\d.e-]+)", b).group(1))
            res = re.search(r"m_Resolution: (-?\d)", b)
            lm = re.search(r"m_Lightmapping: (\d)", b)
            aktif, ad = go_aktif.get(go, (True, "?"))
            isiklar.append((ad, ["Spot","Dir","Point","Area"][tur] if tur < 4 else str(tur), golge, ac and aktif, men, yog, lm.group(1) if lm else "?"))
        elif b.startswith("215 &"):
            say["ReflectionProbe"] += 1
        elif b.startswith("198 &"):
            say["ParticleSystem"] += 1
        elif b.startswith("82 &"):
            say["AudioSource"] += 1
        elif b.startswith("205 &"):
            say["LODGroup"] += 1
    print("==", yol)
    acik = [i for i in isiklar if i[3]]
    print("isik toplam", len(isiklar), "acik", len(acik), "golgeli acik", sum(1 for i in acik if i[2] > 0), "baked", sum(1 for i in isiklar if i[6] == "2"), "mixed", sum(1 for i in isiklar if i[6] == "1"))
    ad_say = collections.Counter((re.sub(r"[\s(]*\d+\)?$", "", i[0]), i[1], i[2]) for i in acik)
    for (ad, tur, g), n in ad_say.most_common(25):
        print("  ", n, "x", ad, tur, "golge" if g else "")
    print("  ", dict(say))

