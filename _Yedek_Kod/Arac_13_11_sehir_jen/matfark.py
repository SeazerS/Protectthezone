import sys, difflib, io
r, k = sys.argv[1], sys.argv[2]
for f in sys.argv[3:]:
    a = io.open(r + "/" + f, encoding="utf-8", errors="replace").read().splitlines()
    b = io.open(k + "/" + f, encoding="utf-8", errors="replace").read().splitlines()
    d = [l for l in difflib.unified_diff(a, b, lineterm="", n=0) if not l.startswith(("---", "+++", "@@"))]
    print("=====", f, len(d), "satir fark")
    print("\n".join(d[:10]))
