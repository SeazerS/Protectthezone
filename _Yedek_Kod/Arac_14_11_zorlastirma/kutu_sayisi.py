import sys, io, re
for yol in sys.argv[1:]:
    t = io.open(yol, encoding="utf-8").read()
    yeni, n = re.subn(r"^(  maxBoxCount: )\d+$", r"\g<1>3", t, flags=re.M)
    io.open(yol, "w", encoding="utf-8", newline="").write(yeni)
    print(yol.split("\\")[-1], "degisen:", n)