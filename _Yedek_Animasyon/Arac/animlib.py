"""Unity .anim (YAML) icin kucuk okuyucu/yazici. Sadece bu projedeki
duzenli yapiyi destekler (Euler/Position egrileri + EditorCurves)."""
import re

KEY_FIELDS = ["serializedVersion", "time", "value", "inSlope", "outSlope",
              "tangentMode", "weightedMode", "inWeight", "outWeight"]


def parse_vec(s):
    m = re.match(r"\{x: (\S+), y: (\S+), z: (\S+)\}", s.strip())
    return [float(m.group(1)), float(m.group(2)), float(m.group(3))]


def fmt(v):
    if isinstance(v, list):
        return "{x: %s, y: %s, z: %s}" % tuple(fmt(c) for c in v)
    if isinstance(v, int):
        return str(v)
    # ustel gosterim (3e-07) yerine duz ondalik: Unity'nin okuyucusu icin en guvenlisi
    r = ("%.7f" % float(v)).rstrip("0").rstrip(".")
    if r in ("-0", "", "-"):
        r = "0"
    return r


def hermite(keys, t):
    if t <= keys[0]["time"]:
        return keys[0]["value"]
    if t >= keys[-1]["time"]:
        return keys[-1]["value"]
    lo, hi = 0, len(keys) - 1
    while hi - lo > 1:
        mid = (lo + hi) // 2
        if keys[mid]["time"] <= t:
            lo = mid
        else:
            hi = mid
    a, b = keys[lo], keys[hi]
    h = b["time"] - a["time"]
    u = (t - a["time"]) / h
    m0 = a["outSlope"] * h
    m1 = b["inSlope"] * h
    u2, u3 = u * u, u * u * u
    return ((2 * u3 - 3 * u2 + 1) * a["value"] + (u3 - 2 * u2 + u) * m0
            + (-2 * u3 + 3 * u2) * b["value"] + (u3 - u2) * m1)


def load(path):
    text = open(path, "r", encoding="utf-8", newline="").read()
    crlf = "\r\n" in text
    lines = text.replace("\r\n", "\n").split("\n")
    return lines, crlf


def find_section(lines, name):
    start = None
    for i, l in enumerate(lines):
        if l == "  %s:" % name or l == "  %s: []" % name:
            start = i
            break
    if start is None:
        return None, None
    if lines[start].endswith("[]"):
        return start, start + 1
    j = start + 1
    while j < len(lines) and (lines[j].startswith("  - ") or lines[j].startswith("    ")):
        j += 1
    return start, j


def _read_key(lines, i, end, scalar):
    key = {}
    i += 1
    while i < end and lines[i].startswith("        "):
        k, v = lines[i].strip().split(": ", 1)
        if v.startswith("{"):
            key[k] = parse_vec(v)
        else:
            key[k] = float(v)
        i += 1
    return key, i


def parse_curves(lines, start, end, scalar):
    """Her oge: keys, head/tail satirlari, path, attribute, orijinal satir araligi."""
    curves = []
    cur = None
    i = start + 1
    while i < end:
        l = lines[i]
        if l.startswith("  - "):
            if cur is not None:
                cur["end"] = i
            cur = {"keys": [], "head": [], "tail": [], "path": None, "attribute": None,
                   "first": l, "start": i}
            curves.append(cur)
            i += 1
            continue
        if l == "      m_Curve:":
            i += 1
            continue
        if l == "      m_Curve: []":
            cur["head"].append(l)
            i += 1
            continue
        if l.startswith("      - serializedVersion: 3"):
            key, i = _read_key(lines, i, end, scalar)
            cur["keys"].append(key)
            continue
        s = l.strip()
        if s.startswith("path: "):
            cur["path"] = s[6:]
        if s.startswith("attribute: "):
            cur["attribute"] = s[11:]
        (cur["tail"] if cur["keys"] else cur["head"]).append(l)
        i += 1
    if cur is not None:
        cur["end"] = end
    return curves


def render_item(c):
    out = [c["first"]] + list(c["head"]) + ["      m_Curve:"]
    for k in c["keys"]:
        out.append("      - serializedVersion: 3")
        for f in KEY_FIELDS[1:]:
            v = k[f]
            if f in ("tangentMode", "weightedMode"):
                out.append("        %s: %d" % (f, int(v)))
            else:
                out.append("        %s: %s" % (f, fmt(v)))
    out += list(c["tail"])
    return out
