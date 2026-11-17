import sys, io
yol = sys.argv[1]
t = io.open(yol, encoding="utf-8").read()
degis = [("  damlaSayisi: 3200\n", "  damlaSayisi: 1900\n"), ("  damlaRengi: {r: 0.62, g: 0.7, b: 0.84, a: 0.3}\n", "  damlaRengi: {r: 0.62, g: 0.7, b: 0.84, a: 0.24}\n"),
         ("  sicramaSayisi: 240\n", "  sicramaSayisi: 140\n"), ("  yagmurSes: 0.45\n", "  yagmurSes: 0.35\n")]
for e, y in degis:
    n = t.count(e); t = t.replace(e, y); print(e.strip(), "->", y.strip(), "(", n, ")")
io.open(yol, "w", encoding="utf-8", newline="").write(t)