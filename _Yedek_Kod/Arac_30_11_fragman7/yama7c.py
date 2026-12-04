# -*- coding: utf-8 -*-
# 3. tur (kullanici: "videoda hala ufak tefek takilma ve sorunlar var"): takilma_olc.py + kaynak hiz degisimleri incelemesi.
# - y_dusuk: kaynakta agir cekim (0.35x) 0.9 sn sonra bir anda 1x'e donuyordu (sicrama) -> cikista hiz rampasi (agir -> normal yumusak)
# - suru_kosu kesiti agir cekimin basladigi kareden once biter
# - bilincalti tek kareler (karartma, kart6) ve sokak / siluet titremesi kaldirildi; lamba titremesindeki tek karelik %45 kararma %22'ye, seyrek
# - bazi gecislere kisa harman (soguk acilis, yanki perdesi, Sehir)
# python yama7c.py  (yama7.py'yi gunceller, sonra yama7.py)
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "yama7.py")
s = io.open(p, encoding="utf-8").read()
R = [
    ('V(Y8, KF["y_dusuk"], 3.6, stil="gece", isik=1.3, zoom=1.15, odak=(0.5, 0.58), etiket="y_dusuk",',
     'V(Y8, KF["y_dusuk"], 3.6, hiz=[(0.0, 1.0), (0.10, 2.9), (0.115, 1.0), (1.0, 1.0)], stil="gece", isik=1.3, zoom=1.15, odak=(0.5, 0.58), etiket="y_dusuk",'),
    ('V(SN8, KF["suru_kosu"], 3.0,', 'V(SN8, KF["suru_kosu"], 2.9,'),
    ('etiket="karartma", ca=1, titre=0.5, bilinc=[(18, 2, S4, 360, 3.0, (0.51, 0.25))])', 'etiket="karartma", ca=1, titre=0.25, harman=4)'),
    ('KART("ONLAR DURMUYOR.", 1.0, px=84, etiket="kart6", vurus=1.0, flas=0.3, whoosh=False, bilinc=[(14, 1, S4, 950, 2.6, (0.47, 0.17))])',
     'KART("ONLAR DURMUYOR.", 1.0, px=84, etiket="kart6", vurus=1.0, flas=0.3, whoosh=False)'),
    ('etiket="sokak", vurus=0.0, titre=0.12,', 'etiket="sokak", vurus=0.0,'),
    ('V(SN8, KF["siluet"], 3.5, stil="gece", isik=1.15, etiket="siluet", vurus=0.0, titre=0.1)', 'V(SN8, KF["siluet"], 3.5, stil="gece", isik=1.15, etiket="siluet", vurus=0.0, harman=8)'),
    ('V(Y8, KF["y_teleyakin"], 3.4, stil="gece", isik=1.3, etiket="y_teleyakin", vurus=0.5)', 'V(Y8, KF["y_teleyakin"], 3.4, stil="gece", isik=1.3, etiket="y_teleyakin", vurus=0.5, harman=5)'),
    ('V(Y7, KF["y_mudahale"], 2.0, stil="gece", isik=1.3, etiket="y_mudahale", vurus=0.5, cikisKarart=4,', 'V(Y7, KF["y_mudahale"], 2.0, stil="gece", isik=1.3, etiket="y_mudahale", vurus=0.5, cikisKarart=4, harman=5,'),
    ('V(S6, KF["bombaci"], 0.9, stil="yagmur", vurus=0.6, etiket="bombaci", isik=1.3)', 'V(S6, KF["bombaci"], 0.9, stil="yagmur", vurus=0.6, etiket="bombaci", isik=1.3, harman=4)'),
]
for a, b in R:
    assert s.count(a) == 1, (a[:60], s.count(a))
    s = s.replace(a, b)
# motor: lamba titremesindeki tek karelik sert kararma (takilma gibi okunuyor) yumusatilir
a = "s = s[:i0] + KURGU + s[i1:]"
assert s.count(a) == 1
s = s.replace(a, a + "\ndegis('v = 1 - guc * (0.05 * abs(r.normal()) + (0.45 if r.random() < 0.05 else 0.0))', 'v = 1 - guc * (0.05 * abs(r.normal()) + (0.22 if r.random() < 0.03 else 0.0))')")
io.open(p, "w", encoding="utf-8").write(s)
print("yama7.py guncellendi (3. tur)")
