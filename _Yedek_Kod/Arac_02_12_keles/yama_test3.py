# -*- coding: utf-8 -*-
# yama_test.py 3. tur: kovanin oyuncuya uzakligi (yere inen kovanlar 2-4 m'de olmali)
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "yama_test.py")
s = io.open(p, encoding="utf-8").read()
a = """        Sonra(40, () => L($"dik + 1.3 sn: yerde kovan {olcum.Last().Split('\\t')[11]}, aktif {olcum.Last().Split('\\t')[10]}"));"""
assert s.count(a) == 1
s = s.replace(a, """        Sonra(40, () =>
        {
            var yerde = ak.Kovan_Prefab.Where(k => k != null && k.activeInHierarchy).Select(k => Vector3.Distance(new Vector3(k.transform.position.x, 0f, k.transform.position.z), new Vector3(fpc.transform.position.x, 0f, fpc.transform.position.z))).OrderBy(m => m).ToList();
            L($"dik + 1.3 sn: yerde kovan {olcum.Last().Split('\\t')[11]}, aktif {olcum.Last().Split('\\t')[10]}, oyuncuya yatay uzaklik medyan {(yerde.Count > 0 ? yerde[yerde.Count / 2] : -1):F1} m (en az {(yerde.Count > 0 ? yerde[0] : -1):F1}, en cok {(yerde.Count > 0 ? yerde[yerde.Count - 1] : -1):F1})");
        });""")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("yama_test3 tamam")
