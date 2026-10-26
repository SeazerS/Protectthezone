import sys
import animlib as A
from humanize import hermite

orig_path, new_path = sys.argv[1], sys.argv[2]
ol, ocr = A.load(orig_path)
nl, ncr = A.load(new_path)
ok = True


def fail(msg):
    global ok
    ok = False
    print("HATA:", msg)


SECS = ["m_EditorCurves", "m_PositionCurves", "m_EulerCurves"]


def strip_sections(lines):
    out, skip = [], False
    i = 0
    while i < len(lines):
        l = lines[i]
        if any(l == "  %s:" % s for s in SECS):
            i += 1
            while i < len(lines) and (lines[i].startswith("  - ") or lines[i].startswith("    ")):
                i += 1
            continue
        out.append(l)
        i += 1
    return out


a, b = strip_sections(ol), strip_sections(nl)
diff = [(x, y) for x, y in zip(a, b) if x != y]
if len(a) != len(b):
    fail("bolum disi satir sayisi farkli %d vs %d" % (len(a), len(b)))
diff = [d for d in diff if not d[0].strip().startswith("m_StopTime:")]   # nefes kliplerinde sure degisir
if len(diff) != 1 or not diff[0][0].startswith("  m_Name:"):
    fail("bolum disi beklenmeyen fark: %s" % diff[:3])
print("bolum disi farklar:", diff)

res = {}
for tag, scalar in (("m_EditorCurves", True), ("m_PositionCurves", False), ("m_EulerCurves", False)):
    res[tag] = []
    for lines in (ol, nl):
        s, e = A.find_section(lines, tag)
        res[tag].append(A.parse_curves(lines, s, e, scalar))
    o, n = res[tag]
    if len(o) != len(n):
        fail("%s oge sayisi %d -> %d" % (tag, len(o), len(n)))
    for x, y in zip(o, n):
        if (x["path"], x["attribute"]) != (y["path"], y["attribute"]):
            fail("%s sira/yol farki %s %s" % (tag, x["path"], y["path"]))
        for k in y["keys"]:
            for f in ("time", "value", "inSlope", "outSlope"):
                vals = k[f] if isinstance(k[f], list) else [k[f]]
                # orijinaldeki 'sabit adim' egrileri Infinity egim tasir; bunlar birebir korunur
                if any(v != v or (abs(v) > 1e6 and abs(v) != float("inf")) for v in vals):
                    fail("%s %s bozuk deger %s" % (tag, y["path"], k[f]))
        ts = [k["time"] for k in y["keys"]]
        unchanged = [k["time"] for k in x["keys"]] == ts   # orijinaldeki (ornegin cift anahtarli) egriler oldugu gibi birakilir
        if not unchanged and (ts != sorted(ts) or len(set(round(t, 6) for t in ts)) != len(ts)):
            fail("%s %s zamanlar sirasiz/yinelenen" % (tag, y["path"]))

# editor kanallari ile runtime vektor egrileri ayni degerleri vermeli
ed = {(c["path"], c["attribute"]): c for c in res["m_EditorCurves"][1]}
maxdiff = 0
for tag, attr in (("m_PositionCurves", "m_LocalPosition"), ("m_EulerCurves", "localEulerAnglesRaw")):
    for c in res[tag][1]:
        for ai, ax in enumerate("xyz"):
            e = ed.get((c["path"], "%s.%s" % (attr, ax)))
            if e is None:
                fail("editor kanali yok: %s %s.%s" % (c["path"], attr, ax))
                continue
            vk = [{"time": k["time"], "value": k["value"][ai], "inSlope": k["inSlope"][ai],
                   "outSlope": k["outSlope"][ai]} for k in c["keys"]]
            for i in range(0, 300):
                t = i * 0.01
                d = abs(hermite(vk, t) - hermite(e["keys"], t))
                maxdiff = max(maxdiff, d if attr == "localEulerAnglesRaw" else d * 1000)
print("editor/runtime en buyuk fark (euler derece, konum mm): %.5f" % maxdiff)
if maxdiff > 0.05:
    fail("editor ve runtime egrileri uyusmuyor")
print("SONUC:", "TAMAM" if ok else "HATALI")
