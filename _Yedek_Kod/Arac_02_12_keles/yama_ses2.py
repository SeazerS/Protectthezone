# -*- coding: utf-8 -*-
# ses_uret_keles.py 2. duzeltme: kuyruk dilimleri sonraki atistan once biter; 9 mm kovanin 10 kHz cizgisi + ikinci sekmesinin kesik basi
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ses_uret_keles.py")
s = io.open(p, encoding="utf-8").read()
def degis(a, b):
    global s
    assert s.count(a) == 1, a[:50]
    s = s.replace(a, b)
degis("0.32, 0.95, 11)", "0.32, 0.85, 11)")
degis("2.43, 1.1, 12)", "2.43, 0.95, 12)")
degis("for i, (kay, bas) in enumerate([(kovan_d, 0.035), (kovan_d, 0.185), (kovan9, 0.065), (kovan9, 0.195)]):\n    y = dilim(kay, bas, 0.16)",
      "for i, (kay, bas, sure) in enumerate([(kovan_d, 0.035, 0.16), (kovan_d, 0.185, 0.16), (kovan9, 0.065, 0.1), (kovan9, 0.195, 0.16)]):\n    y = dilim(kay, bas, sure, 0.0005, 0.02)")
degis("centik(y, [7213, 10820, 14426])", "centik(y, [7213, 10200, 10820, 14426], 0.03)")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("yama_ses2 tamam")
