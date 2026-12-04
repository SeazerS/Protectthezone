# -*- coding: utf-8 -*-
# Ak47 ornegindeki Kovan_Prefab gecersiz kilmalari -> sahne nesneleri: ad, bilesenler, Rigidbody ayarlari, collider; Kovan_Point (salt okunur).
# python kovan_bul2.py <sahne.unity>
import re, sys

metin = open(sys.argv[1], encoding="utf-8", errors="replace").read()
b = {}
for m in re.finditer(r"(?ms)^--- !u!(\d+) &(-?\d+)( stripped)?.*?\n(.*?)(?=^--- |\Z)", metin):
    b[m.group(2)] = (m.group(1), m.group(4))
TIP = {"1": "GameObject", "4": "Transform", "54": "Rigidbody", "82": "AudioSource", "114": "MonoBehaviour", "65": "BoxCollider", "136": "CapsuleCollider",
       "64": "MeshCollider", "23": "MeshRenderer", "33": "MeshFilter", "135": "SphereCollider", "1001": "PrefabInstance"}
refs = re.findall(r"propertyPath: (Kovan_Prefab\.Array\.data\[\d\]|Kovan_Point|Olu_Kovan_Prefab|Olu_Kovan_Point)\s*\n\s*value:.*?\n\s*objectReference: \{fileID: (-?\d+)", metin)
print(refs)
for yol, fid in refs:
    t, g = b.get(fid, ("?", ""))
    print("==", yol, fid, TIP.get(t, t))
    if t == "1":
        print("   ad", re.search(r"m_Name: (.*)", g).group(1), "aktif", re.search(r"m_IsActive: (\d)", g).group(1), "katman", re.search(r"m_Layer: (\d+)", g).group(1), "etiket", re.search(r"m_TagString: (.*)", g).group(1))
        for c in re.findall(r"component: \{fileID: (-?\d+)\}", g):
            ct, cg = b.get(c, ("?", ""))
            ek = ""
            if ct == "54":
                ek = " ".join(re.findall(r"(m_Mass: [\d\.]+|m_Drag: [\d\.]+|m_AngularDrag: [\d\.]+|m_IsKinematic: \d|m_Interpolate: \d|m_CollisionDetection: \d)", cg))
            if ct == "114":
                s = re.search(r"m_Script: \{fileID: \d+, guid: ([0-9a-f]+)", cg); ek = s.group(1) if s else ""
            if ct in ("65", "136", "135", "64"):
                ek = " ".join(re.findall(r"(m_IsTrigger: \d|m_Material: \{fileID: -?\d+[^}]*\})", cg))
            print("     ", TIP.get(ct, ct), ek)
        if refs and yol.endswith("[5]"):
            pass
    elif t == "4":
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)", g)
        print("   transform of", b.get(go.group(1), ("", ""))[1][:0], re.search(r"m_Name: (.*)", b.get(go.group(1), ("", "m_Name: ?"))[1]).group(1) if go else "")
