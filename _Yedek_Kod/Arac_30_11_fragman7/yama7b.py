# -*- coding: utf-8 -*-
# 2. tur (ajanli kare denetimi sonrasi): son mermi ucusundaki bozuk kare (64) atlanir, y_dusuk / y_yanyana kirpilir (ust bant etiketi, HUD paneli),
# karartma karti yerine yagmurlu sokak, karanlik kisa kesitler (polis, keles2, dev) cikti, y_tele tek (tele yakin uzadi), suru kosusu ile agir cekim
# ayri anlar, kartlar uzadi, bossa ates eden yankida T-poz yerine hamle anlari. python yama7b.py  (yama7.py'yi gunceller, sonra yama7.py calistirilir)
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "yama7.py")
s = io.open(p, encoding="utf-8").read()
R = [
    ('V(SN8, KF["sokak"], 5.5, stil="gece", isik=1.15,', 'V(SN8, KF["sokak"], 6.0, stil="gece", isik=1.25,'),
    ('V(GC, "seg:lamba+30", 1.4, stil="gece", etiket="lamba", titre=0.6, zoom=1.05,', 'V(GC, "seg:lamba+30", 1.4, stil="gece", etiket="lamba", titre=0.6, zoom=1.09,'),
    ('V(SN8, KF["siluet"], 3.2,', 'V(SN8, KF["siluet"], 3.5,'),
    ('V(SN8, KF["jen_yakin"], 1.8, stil="gece", isik=1.2,', 'V(SN8, KF["jen_yakin"], 1.8, stil="gece", isik=1.35,'),
    ('V(Y8, KF["y_dusuk"], 3.4, stil="gece", isik=1.3, etiket="y_dusuk",', 'V(Y8, KF["y_dusuk"], 3.6, stil="gece", isik=1.3, zoom=1.15, odak=(0.5, 0.58), etiket="y_dusuk",'),
    ('V(Y7, KF["y_tele"], 2.0, stil="gece", isik=1.3, etiket="y_tele", vurus=0.6)\n', ''),
    ('V(Y8, KF["y_teleyakin"], 3.0,', 'V(Y8, KF["y_teleyakin"], 3.4,'),
    ('V(Y7, KF["y_yanyana"], 2.6, stil="gece", isik=1.25, etiket="y_yanyana", vurus=0.5, alt_y=UST,',
     'V(Y7, KF["y_yanyana"], 2.6, stil="gece", isik=1.25, zoom=1.2, odak=(0.5, 0.6), etiket="y_yanyana", vurus=0.5, alt_y=UST,'),
    ('V(S6, "seg:karartma+30", 0.9, stil="yagmur", vurus=0.6, etiket="karartma", ca=1, titre=0.5, bilinc=[(18, 2, S4, 360, 3.0, (0.51, 0.25))])',
     'V(S6, "seg:sokak+50", 0.9, stil="yagmur", vurus=0.6, etiket="karartma", ca=1, titre=0.5, bilinc=[(18, 2, S4, 360, 3.0, (0.51, 0.25))])'),
    ('V(S6, "ev:fener+6", 1.4, stil="yagmur",', 'V(S6, "ev:fener+6", 1.6, stil="yagmur",'),
    ('V(S6, "seg:polis+67", 0.6, stil="yagmur", vurus=0.6, etiket="polis", isik=1.7)\n', ''),
    ('"suru_kosu": "seg:suru_kosu+96"', '"suru_kosu": "seg:suru_kosu+40"'),
    ('V(SN8, KF["suru_kosu"], 2.8,', 'V(SN8, KF["suru_kosu"], 3.0,'),
    ('KART("BÖLÜM 2", 1.1,', 'KART("BÖLÜM 2", 1.4,'),
    ('KART("DÖRT ZORLUK.", 1.1,', 'KART("DÖRT ZORLUK.", 1.4,'),
    ('V(B8, "seg:yuz+8", 2.0,', 'V(B8, "seg:yuz+8", 2.3,'),
    ('"y_boss": "seg:boss_yanki+16"', '"y_boss": "seg:boss_yanki+95"'),
    ('V(Y7B, KF["y_boss"], 2.6,', 'V(Y7B, KF["y_boss"], 2.1,'),
    ('KART("ONLAR DURMUYOR.", 0.8,', 'KART("ONLAR DURMUYOR.", 1.0,'),
    ('V(K6, KF["suru"], 1.2,', 'V(K6, KF["suru"], 1.5,'),
    ('V(S6, "seg:kosu+40", 0.5, stil="yagmur", vurus=0.8, etiket="keles2", isik=1.3)\n', ''),
    ('V(F1, "cekim:dev+8", 0.5, stil="gece", vurus=0.5, etiket="dev", zoom=1.08, ses=False, titre=0.4, isik=1.45)\n', ''),
    ('V(SN8, KF["suru_yavas"], 1.3,', 'V(SN8, KF["suru_yavas"], 1.6,'),
    ('V(Y7, KF["y_yanyana_c"], 1.0,', 'V(Y7, KF["y_tele"], 1.0,'),
    ('V(KIL, 42, 1.4, stil="kil", etiket="kil_ucus")', 'V(KIL, 44, 0.6, stil="kil", etiket="kil_ucus")\nV(KIL, 67, 0.7, stil="kil", etiket="kil_yakin")'),
    ('SESSIZ_SEHIR = (T["karartma"] + 0.35, T["polis"])', 'SESSIZ_SEHIR = (T["karartma"] + 0.35, T["bombaci"])'),
]
for a, b in R:
    assert s.count(a) == 1, (a[:60], s.count(a))
    s = s.replace(a, b)
# kalp: Sehir karartmasi artik bombaciya kadar
a = '''_tt = T0["siluet"] + 0.2'''
assert s.count(a) == 1
s = s.replace('''      \'\'\'_tt = T0["kart4"] + 0.3; _ara = 0.7                            # zorluk kartindan bossa hizlanan kalp\'\'\',
      \'\'\'_tt = T0["siluet"] + 0.2''', '''      \'\'\'_tt = T0["kart4"] + 0.3; _ara = 0.7                            # zorluk kartindan bossa hizlanan kalp\'\'\',
      \'\'\'_tt = T0["siluet"] + 0.2''')
s = s.replace('''s = s[:i0] + KURGU + s[i1:]''', '''s = s[:i0] + KURGU + s[i1:]
degis('while _tt < T0["polis"] - 0.2:', 'while _tt < T0["bombaci"] - 0.2:')''')
io.open(p, "w", encoding="utf-8").write(s)
print("yama7.py guncellendi")
