import sys
import numpy as np
import fk

W = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets"


def make_rig(weapon, anim):
    r = fk.Rig(W + r"\Prefab\Weapons\%s.prefab" % weapon, anim)
    if weapon == "Sniper":
        # ic ice prefab: Silah/springfield (kimlik donusumu), bolt vs. springfield'in cocugu
        for p, par in (("Silah/springfield", "Silah"), ("Silah/springfield/bolt", "Silah/springfield")):
            r.nodes[p] = dict(pos=np.zeros(3), rot=np.array([0, 0, 0, 1.0]), scale=np.ones(3), parent=par)
    return r


def angle_deg(R):
    c = (np.trace(R) - 1) / 2
    return math.degrees(math.acos(max(-1, min(1, c))))


import math


def report(weapon, anim, gun, hands, times, label):
    r = make_rig(weapon, anim)
    print("== %s  (%s)" % (label, anim.split("\\")[-1]))
    for h in hands:
        base = fk.rel(r, h, gun, 0.0)
        worst_p, worst_r, tp, tr = 0, 0, 0, 0
        for t in times:
            m = fk.rel(r, h, gun, t)
            dp = np.linalg.norm(m[:3, 3] - base[:3, 3]) * 1000  # silah uzayinda (olcek 1) -> mm
            Rm, Rb = m[:3, :3], base[:3, :3]
            nm, nb = np.cbrt(abs(np.linalg.det(Rm))), np.cbrt(abs(np.linalg.det(Rb)))
            dr = angle_deg((Rm / nm) @ (Rb / nb).T)
            if dp > worst_p:
                worst_p, tp = dp, t
            if dr > worst_r:
                worst_r, tr = dr, t
        print("   %-34s en buyuk kayma: %6.1f mm (t=%.2f)   donus farki: %5.1f derece (t=%.2f)" %
              (h.split("/")[-2] + "/" + h.split("/")[-1], worst_p, tp, worst_r, tr))


if __name__ == "__main__":
    A = W + r"\Animasyon"
    ts = lambda T: [i * 0.02 for i in range(int(T / 0.02) + 1)]
    cases = [
        ("Sniper", A + r"\Sniper\AtesEt.anim", "Silah/springfield", 0.9167, "SNIPER ates ORIJINAL"),
        ("Sniper", A + r"\Sniper\AtesEt_Gercekci.anim", "Silah/springfield", 0.9167, "SNIPER ates YENI(onceki surum)"),
        ("Magnum", A + r"\Magnum\AtesEt.anim", "Silah/gun_complete_v2", 0.5, "MAGNUM ates ORIJINAL"),
        ("Magnum", A + r"\Magnum\AtesEt_Gercekci.anim", "Silah/gun_complete_v2", 0.5, "MAGNUM ates YENI(onceki surum)"),
        ("Magnum", A + r"\Magnum\MermiDegistirme.anim", "Silah/gun_complete_v2", 2.75, "MAGNUM sarjor ORIJINAL"),
        ("Magnum", A + r"\Magnum\MermiDegistirme_Gercekci.anim", "Silah/gun_complete_v2", 2.75, "MAGNUM sarjor YENI(onceki surum)"),
        ("Sniper", A + r"\Sniper\MermiDegistirme.anim", "Silah/springfield", 4.65, "SNIPER sarjor ORIJINAL"),
        ("Sniper", A + r"\Sniper\MermiDegistirme_Gercekci.anim", "Silah/springfield", 4.65, "SNIPER sarjor YENI(onceki surum)"),
    ]
    for weapon, anim, gun, T, label in cases:
        hands = ["Game_engine/lowerarm_l.001/hand_l", "Game_engine/lowerarm_r.001/hand_r"]
        report(weapon, anim, gun, hands, ts(T), label)
