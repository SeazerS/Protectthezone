# -*- coding: utf-8 -*-
# sahnede kovan sesi (BLLTShel) kullanan AudioSource'lar ve sahiplerinin bilesenleri; Ak47.Kovan_Prefab dizisi (salt okunur).
# python kovan_bul.py <sahne.unity>
import re, sys

metin = open(sys.argv[1], encoding="utf-8", errors="replace").read()
b = {}
for m in re.finditer(r"(?ms)^--- !u!(\d+) &(-?\d+)( stripped)?.*?\n(.*?)(?=^--- |\Z)", metin):
    b[m.group(2)] = (m.group(1), m.group(4))
KOVAN_SES = "f484caac7c0b5ae4790046c9b82661f8"
TIP = {"1": "GameObject", "4": "Transform", "54": "Rigidbody", "82": "AudioSource", "114": "MonoBehaviour", "65": "BoxCollider", "136": "CapsuleCollider",
       "64": "MeshCollider", "23": "MeshRenderer", "33": "MeshFilter", "135": "SphereCollider"}


def ad(go):
    if go in b:
        a = re.search(r"m_Name: (.*)", b[go][1])
        return a.group(1) if a else "?"
    return "?"


sahipler = []
for fid, (tip, govde) in b.items():
    if tip == "82" and KOVAN_SES in govde:
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)", govde).group(1)
        po = re.search(r"m_PlayOnAwake: (\d)", govde)
        v = re.search(r"(?m)^  m_Volume: (.*)$", govde)
        sb = re.search(r"(?ms)panLevelCustomCurve:.*?value: ([\d\.]+)", govde)
        sahipler.append(go)
        print("AudioSource", fid, "->", ad(go), "playOnAwake", po.group(1) if po else "?", "ses", v.group(1) if v else "?", "3B", sb.group(1) if sb else "?")
print("kovan sesli nesne:", len(sahipler))
if sahipler:
    go = sahipler[0]
    comps = re.findall(r"component: \{fileID: (-?\d+)\}", b[go][1])
    for c in comps:
        t, g = b.get(c, ("?", ""))
        s = re.search(r"m_Script: \{fileID: \d+, guid: ([0-9a-f]+)", g)
        print("   bilesen", TIP.get(t, t), s.group(1) if s else "", re.search(r"m_IsKinematic: (\d)", g).group(0) if t == "54" and re.search(r"m_IsKinematic: (\d)", g) else "")
    tag = re.search(r"m_TagString: (.*)", b[go][1])
    lay = re.search(r"m_Layer: (\d+)", b[go][1])
    print("   etiket", tag.group(1) if tag else "?", "katman", lay.group(1) if lay else "?")
