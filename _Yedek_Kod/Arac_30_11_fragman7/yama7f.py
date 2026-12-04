# -*- coding: utf-8 -*-
# 5. tur kisaltmalari (sniper dizisi ~2 sn ekledi; toplam 100 sn'nin altinda kalsin): yama7.py'ye uygulanir. python yama7f.py
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "yama7.py")
s = io.open(p, encoding="utf-8").read()
R = [
    ('V(Y8, KF["y_dusuk"], 3.2,', 'V(Y8, KF["y_dusuk"], 3.0,'),
    ('V(YK2, "seg:sok+100", 1.0,', 'V(YK2, "seg:sok+100", 0.8,'),
    ('KART("SON JENERATÖRÜ", 1.3,', 'KART("SON JENERATÖRÜ", 1.2,'),
    ('BASLIK(5.2, 2.5, 3.3, 4.4)', 'BASLIK(4.8, 2.3, 3.0, 4.0)'),
    ('V(YK2, "seg:bomba_pisir+78", 0.9,', 'V(YK2, "seg:bomba_pisir+78", 0.7,'),
]
for a, b in R:
    n = s.count(a)
    if n != 1:
        print("BULUNAMADI (%d):" % n, a); continue
    s = s.replace(a, b); print("ok:", b)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("yama7f tamam")
