# eski silahlarin govde uzayinda: namlu ekseni (PCA), uzunluk, ellerin eksene gore yeri, oyuncu yukari/ileri yonu
import json, os, sys, numpy as np

K = sys.argv[1]
J = json.load(open(os.path.join(K, "cerceve.json"), encoding="utf-8-sig"))


def obj_oku(ad):
    vs = []
    for s in open(os.path.join(K, ad), encoding="utf-8"):
        if s.startswith("v "):
            vs.append([float(x) for x in s.split()[1:4]])
    return np.array(vs)


for ad, s in J.items():
    print("=" * 30, ad, "govde:", s["govde"])
    govde = s["parcalar"][s["govde"]]
    V = obj_oku(govde["obj"])
    mn, mx = V.min(0), V.max(0)
    merkez = V.mean(0)
    # PCA
    C = np.cov((V - merkez).T)
    w, E = np.linalg.eigh(C)
    eksen = E[:, np.argmax(w)]
    namlu = np.array(s.get("namluEfekti", [0, 0, 0]))
    if np.dot(namlu - merkez, eksen) < 0: eksen = -eksen
    yukari = np.array(s["kokYukari"]); ileri = np.array(s["kokIleri"]); sag = np.array(s["kokSag"])
    # eksene gore koordinat: t (eksen boyunca, merkezden), yukari bileseni (eksene dik), sag bileseni
    yuk_d = yukari - np.dot(yukari, eksen) * eksen; yuk_d /= np.linalg.norm(yuk_d)
    sag_d = np.cross(eksen, yuk_d)
    proj = (V - merkez) @ eksen
    print(f"govde ag: v{len(V)}  sinir min{np.round(mn,4)} max{np.round(mx,4)}  boyut {np.round(mx-mn,4)}")
    print(f"namlu ekseni (govde uzayi): {np.round(eksen,4)}  | oyuncu yukari {np.round(yukari,3)} ileri {np.round(ileri,3)} sag {np.round(sag,3)}")
    print(f"eksen . ileri = {np.dot(eksen, ileri):.3f}  (1 = namlu tam ileri)")
    print(f"eksen boyunca: on uc {proj.max():.4f}, arka uc {proj.min():.4f}, uzunluk {proj.max()-proj.min():.4f}")
    yuk = (V - merkez) @ yuk_d; sg = (V - merkez) @ sag_d
    print(f"eksene dik: yukari {yuk.min():.4f}..{yuk.max():.4f}, sag {sg.min():.4f}..{sg.max():.4f}")

    def nokta(p, etiket):
        p = np.array(p); d = p - merkez
        print(f"   {etiket:14s} eksen {np.dot(d, eksen):+.4f}  yukari {np.dot(d, yuk_d):+.4f}  sag {np.dot(d, sag_d):+.4f}   (govde uzayi {np.round(p,4)})")
    if "namluEfekti" in s: nokta(s["namluEfekti"], "namlu efekti")
    for k in ["hand_r", "hand_l", "index_03_r", "index_02_r", "index_01_r", "thumb_03_r", "middle_03_r", "index_03_l", "thumb_03_l", "middle_03_l", "pinky_03_r", "pinky_03_l", "lowerarm_r", "lowerarm_l"]:
        if k in s["kemikler"]:
            nokta(s["kemikler"][k]["p"], k)
            if k in ("hand_r", "hand_l"):
                b = s["kemikler"][k]
                for yon in ("ileri", "yukari", "sag"):
                    v = np.array(b[yon]); print(f"        {k}.{yon}: eksen {np.dot(v,eksen):+.3f} yukari {np.dot(v,yuk_d):+.3f} sag {np.dot(v,sag_d):+.3f}")
    nokta(s["kokKonum"], "kok (kamera?)")
    # eksen boyunca govde kesiti: 12 dilimde yukari/asagi/sag genislik (silahin profili)
    print("   profil (eksen boyunca dilimler: t, yukari max, asagi min, yan genislik):")
    kenar = np.linspace(proj.min(), proj.max(), 13)
    for i in range(12):
        m = (proj >= kenar[i]) & (proj < kenar[i + 1])
        if m.sum() < 3: continue
        print(f"     t {kenar[i]:+.4f}..{kenar[i+1]:+.4f}: yukari {yuk[m].max():+.4f} asagi {yuk[m].min():+.4f} sag {sg[m].min():+.4f}..{sg[m].max():+.4f}  (v{m.sum()})")
    for py, p in s["parcalar"].items():
        if py == s["govde"] or "obj" not in p: continue
        Vp = obj_oku(p["obj"])
        d = Vp - merkez
        t = d @ eksen; y = d @ yuk_d; x = d @ sag_d
        M = np.array(p["govdeyeGore"]).reshape(4, 4)
        org = M[:3, 3]
        do = org - merkez
        print(f"   parca {py.split('/')[-1]:22s} v{len(Vp)}: eksen {t.min():+.4f}..{t.max():+.4f} yukari {y.min():+.4f}..{y.max():+.4f} sag {x.min():+.4f}..{x.max():+.4f} | dugum orijini eksen {np.dot(do,eksen):+.4f} yukari {np.dot(do,yuk_d):+.4f} sag {np.dot(do,sag_d):+.4f}")
    # eksen vektorlerini kaydet (Blender icin)
    s["_eksen"] = eksen.tolist(); s["_yukari"] = yuk_d.tolist(); s["_sag"] = sag_d.tolist(); s["_merkez"] = merkez.tolist()
json.dump(J, open(os.path.join(K, "cerceve_eksen.json"), "w", encoding="utf-8"), indent=1)
