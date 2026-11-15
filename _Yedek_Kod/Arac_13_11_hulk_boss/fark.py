import sys, difflib, io
for a, b in [(sys.argv[1], sys.argv[2]), (sys.argv[3], sys.argv[4])]:
    x = io.open(a, encoding="utf-8").read().splitlines(); y = io.open(b, encoding="utf-8").read().splitlines()
    d = [l for l in difflib.unified_diff(x, y, lineterm="", n=1)]
    print("=====", b.split("\\")[-1], len(d), "satir fark")
    print("\n".join(d[:70]))
