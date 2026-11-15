import importlib.util, sys
spec = importlib.util.spec_from_file_location("b", sys.argv[1]); b = importlib.util.module_from_spec(spec)
import io, contextlib
with contextlib.redirect_stdout(io.StringIO()): spec.loader.exec_module(b)
A = dict(b.YENI); A['kutuSayisi'] = 3
B = dict(A); B['mermi'] = [30,28,26,24,20]; B['kutu'] = [0.9,1.0,1.1,1.3,1.45]
C = dict(B); C['adet'] = [[10,4,5,1,0,0],[9,7,7,4,1,0],[9,8,8,6,3,0],[9,10,9,8,5,2],[10,10,9,8,6,3]]; C['boss'] = 11000; C['cagri'] = 9 + 2*5
for ad, d in [("A: 3 kutu", A), ("B: 3 kutu + mermi 30-20, icerik 0.9-1.45", B), ("C: B + boss 11000, cagri 30->35 sn", C)]:
    b.hesapla(d, ad)