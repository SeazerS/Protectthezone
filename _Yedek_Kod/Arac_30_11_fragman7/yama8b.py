# -*- coding: utf-8 -*-
# 1. cekimden sonra duzeltmeler: dunya olcegi buyuk (oyuncu gozu ~2.1 m) -> fener yuzu kafa hizasinda, zombi 3.3 m; jenerator plani yandan 4.8 m,
# zombi kamera eksenine dik yonden gelir (ilk cekimde kamera jeneratorun dibindeydi, zombi gorunmuyordu). python yama8b.py
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "TanitimCek8.cs")
raw = io.open(p, "rb").read(); bom = raw.startswith(b"\xef\xbb\xbf"); s = raw.decode("utf-8-sig")
R = [
('''            Dolly(P0, P0, 1f); KameraYukseklik(1.55f); Fov(50f);
            Bak(anaYaw - 42f, 8f);
            z1 = Dondur(ZombiKoyMutlak(Navda(P0 + ileri * 2.7f + sag * 0.35f), P0, Kadin(), yemHedef));''',
'''            Dolly(P0, P0, 1f); KameraYukseklik(ArgF("-tcFenerYuk", 1.95f)); Fov(50f);
            Bak(anaYaw - 42f, 6f);
            z1 = Dondur(ZombiKoyMutlak(Navda(P0 + ileri * ArgF("-tcFenerUzak", 3.3f) + sag * 0.35f), P0, Kadin(), yemHedef));'''),
('''            Vector3 g = GozYeri(apP, anaYaw + 180f, 3.4f, apP + Vector3.up * 0.9f);
            Vector3 yon = apP - g; yon.y = 0f; yon.Normalize();
            Dolly(g, g + yon * 0.6f, 6f); KameraYukseklik(0.8f); Fov(42f);
            BakNokta(() => apP + Vector3.up * 0.85f);
            Vector3 zp = Navda(apP + Vector3.Cross(Vector3.up, yon) * 5.5f + yon * -1f);''',
'''            Vector3 g = GozYeri(apP, anaYaw + ArgF("-tcJenAci", 135f), ArgF("-tcJenUzak", 4.8f), apP + Vector3.up * 1.0f);
            Vector3 yon = apP - g; yon.y = 0f; yon.Normalize();
            Dolly(g, g + yon * 0.7f, 6f); KameraYukseklik(ArgF("-tcJenYuk", 1.35f)); Fov(40f);
            BakNokta(() => apP + Vector3.up * 1.0f);
            Vector3 dik = Vector3.Cross(Vector3.up, yon);
            Vector3 zp = Navda(apP + dik * 7f + yon * -0.5f);
            if (!Acik(g + Vector3.up * 1.3f, zp + Vector3.up * 1.2f)) zp = Navda(apP - dik * 7f + yon * -0.5f);'''),
]
for a, b in R:
    assert s.count(a) == 1, a[:50]
    s = s.replace(a, b)
io.open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
print("yama8b tamam")
