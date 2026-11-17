# <once.reg> <simdi.reg> <cikti.reg> <anahtar>: simdi'de once'den farkli olan degerleri once'ye dondurur, yeni eklenenleri siler
import io, re, sys
def oku(y):
    t = io.open(y, encoding="utf-16").read()
    return {m.group(1): m.group(2) for m in re.finditer(r'^"([^"]+)"=(.+)$', t, re.M)}
a, b = oku(sys.argv[1]), oku(sys.argv[2])
s = ["Windows Registry Editor Version 5.00", "", "[" + sys.argv[4] + "]"]
for k in sorted(set(a) | set(b)):
    if a.get(k) == b.get(k) or k.startswith("unity.player_session"): continue
    s.append('"%s"=%s' % (k, a[k] if k in a else "-"))
    print(" ", k, b.get(k), "->", a.get(k, "(sil)"))
io.open(sys.argv[3], "w", encoding="utf-16").write("\r\n".join(s) + "\r\n")
print(len(s) - 3, "anahtar geri")
