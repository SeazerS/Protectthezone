# -*- coding: utf-8 -*-
# ses_uret_keles.py 3. duzeltme: 9 mm kovan kaydi (BLLTShel) uzun pirinc cinlamasi tasiyor -> kovan_3/4 ilk iki sekmenin perde kaydirilmis hali
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ses_uret_keles.py")
s = io.open(p, encoding="utf-8").read()
a = "for i, (kay, bas, sure) in enumerate([(kovan_d, 0.035, 0.16), (kovan_d, 0.185, 0.16), (kovan9, 0.065, 0.1), (kovan9, 0.195, 0.16)]):"
assert s.count(a) == 1
s = s.replace(a, "for i, (kay, bas, sure, oran) in enumerate([(kovan_d, 0.035, 0.16, 1.0), (kovan_d, 0.185, 0.16, 1.0), (kovan_d, 0.035, 0.16, 0.88), (kovan_d, 0.185, 0.16, 1.12)]):")
b = "    y = y[int(ilk_yukselis(y) * SR):]\n    y = suz(centik("
assert s.count(b) == 1
s = s.replace(b, "    y = y[int(ilk_yukselis(y) * SR):]\n    if oran != 1.0:\n        y = np.interp(np.arange(int(len(y) / oran)) * oran, np.arange(len(y)), y)\n    y = suz(centik(")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("yama_ses3 tamam")
