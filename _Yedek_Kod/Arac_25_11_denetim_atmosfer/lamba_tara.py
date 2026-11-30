# sahnedeki SokakLambasi bilesenleri: parlayan renderer sayisi, isik sayisi, nesne adi
import re, sys, collections
guid = sys.argv[1]
for yol in sys.argv[2:]:
    t = open(yol, encoding="utf-8", errors="ignore").read()
    bl = t.split("\n--- !u!")
    ad = {}
    for b in bl:
        m = re.match(r"1 &(\d+)", b)
        if m:
            n = re.search(r"m_Name: (.*)", b)
            ad[m.group(1)] = n.group(1).strip() if n else "?"
    say = collections.Counter()
    ornek = {}
    for b in bl:
        if not b.startswith("114 &") or guid not in b:
            continue
        go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b)
        pm = re.search(r"parlayanlar:(.*?)\n  parlayanSira", b, re.S)
        n_parl = len(re.findall(r"fileID: [1-9]", pm.group(1))) if pm else -1
        im = re.search(r"isiklar:(.*?)\n  parlayanlar", b, re.S)
        n_isik = len(re.findall(r"fileID: [1-9]", im.group(1))) if im else -1
        a = re.sub(r"\s*\(\d+\)$", "", ad.get(go.group(1), "?")) if go else "prefab_ici"
        say[(a, n_isik, n_parl)] += 1
    print("==", yol)
    for k, v in say.most_common():
        print("  ", v, "x", k)
