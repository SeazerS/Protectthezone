"""Silah animasyonlarini daha dogal yapar. Orijinal .anim dosyasini OKUR,
yeni bir .anim dosyasi YAZAR (orijinale dokunmaz).

Onemli tasarim kurali (v2): silaha uygulanan her ekstra hareket (geri tepme, sarsinti,
yay-sonum) DUNYA uzayinda 'sert govde' farki olarak hesaplanir ve ayni fark kol
kemiklerine (clavicle_l/r, lowerarm_l/r.001) de uygulanir. Boylece eller silahla
birlikte hareket eder, kayma olmaz. Game_engine kokunun olcegi 10 ve -90 derece
dondurulmus oldugu icin kol kemigi degerleri silah degerleriyle dogrudan kiyaslanamaz;
bu donusum matrislerle cozulur.

Kullanim: python humanize.py <clip> <girdi.anim> <cikti.anim> <weapon> [plot.png]
clip: magnum_fire | magnum_reload | sniper_fire | sniper_reload | magnum_breath | sniper_breath
weapon: Magnum | Sniper
v4: magnum_fire ve sniper_fire yeniden yazildi (tepme kamera uzayinda tasarlaniyor, ayarlar
asagida MAGNUM_* / SNIPER_* sabitleri). Eski (v3) betik: Gercekci_v3_ates/humanize_v3.py
"""
import math
import os
import sys
import numpy as np
import animlib as A
import fk

HZ = 240.0
DT = 1.0 / HZ
POS_ATTR = "m_LocalPosition"
EUL_ATTR = "localEulerAnglesRaw"
PREFABS = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets\Prefab\Weapons"
ARM_NODES = ["Game_engine/clavicle_l", "Game_engine/clavicle_r",
             "Game_engine/lowerarm_l.001", "Game_engine/lowerarm_r.001"]


# --------------------------------------------------------------- orijinal egri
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


def smoothstep(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


# ---------------------------------------------------------------- operatorler
def spring(samples, lead, omega, zeta, tail_blend, orig):
    """Hedefi (lead kadar one cekilmis) yay-sonum filtresiyle izler: hafif gecikme +
    yumusak asma. Son tail_blend saniyede orijinale geri karisir."""
    n = len(samples)
    shift = int(round(lead * HZ))
    x, v = samples[0], 0.0
    out = []
    for i in range(n):
        tgt = samples[min(n - 1, i + shift)]
        a = omega * omega * (tgt - x) - 2 * zeta * omega * v
        v += a * DT
        x += v * DT
        out.append(x)
    T = (n - 1) * DT
    for i in range(n):
        w = smoothstep(((i * DT) - (T - tail_blend)) / tail_blend)
        out[i] = out[i] * (1 - w) + orig[i] * w
    return out


def damped(t, ts, amp, tau, period):
    if t < ts:
        return 0.0
    s = t - ts
    return amp * math.exp(-s / tau) * math.sin(2 * math.pi * s / period)


def recoil_profile(t, lag, ta, tau, period):
    """0'dan baslar, ta'da 1'e cok hizli cikar, sonra sonumlu salinimla (kucuk ters
    sekmeyle) sifira yerlesir."""
    t -= lag
    if t <= 0:
        return 0.0
    if t < ta:
        u = t / ta
        return 1 - (1 - u) ** 2.4
    s = t - ta
    return math.exp(-s / tau) * math.cos(2 * math.pi * s / period)


def kick_env(t, ta, tau):
    """Tepme zarfi: ta saniyede 0'dan 1'e cikar (hizli ama yumusak baslangic), sonra kritik
    sonumle (1+x)e^-x 0'a oturur. Asma/geri sekme YOK; tepede ve birlesimde egim 0."""
    if t <= 0.0:
        return 0.0
    if t < ta:
        u = t / ta
        return 0.5 * u * (2 - u) + 0.5 * u * u * (3 - 2 * u)
    x = (t - ta) / tau
    return (1 + x) * math.exp(-x)


def rot_x_mat(deg):
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def trs_mat(pos, eul=None, rot=None):
    M = np.eye(4)
    M[:3, :3] = fk.euler_mat(*eul) if eul is not None else rot
    M[:3, 3] = pos
    return M


def is_hand(p):
    return p.split("/")[-1] in ("hand_l", "hand_r")


def is_finger(p):
    last = p.split("/")[-1]
    return "hand_" in p and any(f in last for f in ("thumb", "index", "middle", "ring", "pinky"))


HAND_SPRINGS = [
    (is_hand, dict(lead=0.030, omega=17.0, zeta=0.70)),
    (is_finger, dict(lead=0.025, omega=22.0, zeta=0.65)),
]


# ------------------------------------------------------------------ yapilar
class Chan:
    def __init__(self, path, kind, axis, keys):
        self.path, self.kind, self.axis, self.keys = path, kind, axis, keys
        self.dense = None
        self.orig = None


class Ctx:
    def __init__(self, weapon, T, chans):
        self.weapon, self.T, self.chans = weapon, T, chans
        self.n = int(round(T * HZ)) + 1
        self.ts = [i * DT for i in range(self.n)]
        self.changed = set()
        for c3 in chans.values():
            for c in c3.values():
                c.orig = [hermite(c.keys, t) for t in self.ts]
                c.dense = list(c.orig)

        prefab = PREFABS + "\\%s.prefab" % weapon
        self.rig = fk.Rig(prefab)
        if weapon == "Sniper":  # ic ice prefab: Silah/springfield (kimlik donusumu)
            for p, par in (("Silah/springfield", "Silah"),):
                self.rig.nodes[p] = dict(pos=np.zeros(3), rot=np.array([0, 0, 0, 1.0]),
                                         scale=np.ones(3), parent=par)
        self.gun = "Silah/gun_complete_v2" if weapon == "Magnum" else "Silah/springfield"

    def ch(self, path, kind, axis):
        return self.chans.get((path, kind), {}).get(axis)

    def has(self, path, kind):
        return (path, kind) in self.chans

    def mark(self, path, kind):
        self.changed.add((path, kind))

    def kick(self, path, kind, axis, fn):
        c = self.ch(path, kind, axis)
        if c is None:
            return
        c.dense = [c.dense[i] + fn(self.ts[i]) for i in range(self.n)]
        self.mark(path, kind)

    def jolt(self, path, spec, ts_, tau, period):
        for (kind, axis), amp in spec.items():
            self.kick(path, kind, axis, lambda t, amp=amp: damped(t, ts_, amp, tau, period))

    def spring_chan(self, path, **prm):
        for kind in ("pos", "euler"):
            if (path, kind) in self.chans:
                for c in self.chans[(path, kind)].values():
                    c.dense = spring(c.dense, tail_blend=0.2, orig=c.orig, **prm)
                self.mark(path, kind)

    def hand_springs(self):
        for (path, kind) in list(self.chans):
            for pred, prm in HAND_SPRINGS:
                if pred(path):
                    for c in self.chans[(path, kind)].values():
                        c.dense = spring(c.dense, tail_blend=0.2, orig=c.orig, **prm)
                    self.mark(path, kind)
                    break

    # ---- dunya uzayinda saf oteleme (bekleme/nefes icin) -----------------
    def translate_world(self, fn):
        """Silah + kollar: dunya uzayinda fn(t)->(dx,dy,dz) metre oteleme (sert govde).
        Yalnizca konum kanallari gerekir; donus kanali olmasina gerek yok."""
        rig = self.rig
        A_g = rig.world(rig.nodes[self.gun]["parent"], 0.0)[:3, :3]
        A_a = rig.world("Game_engine", 0.0)[:3, :3]
        Ig, Ia = np.linalg.inv(A_g), np.linalg.inv(A_a)
        for path, A_inv in [(self.gun, Ig)] + [(p, Ia) for p in ARM_NODES]:
            c3 = self.chans.get((path, "pos"))
            if c3 is None:
                continue
            for a in "xyz":                      # referans: dinlenme pozu (t=0 degeri)
                v0 = c3[a].orig[0]
                c3[a].orig = [v0] * self.n
                c3[a].dense = [v0] * self.n
            for i, t in enumerate(self.ts):
                d = A_inv @ np.array(fn(t))
                for k, a in enumerate("xyz"):
                    c3[a].dense[i] += d[k]
            self.mark(path, "pos")

    # ---- kamera uzayinda tasarlanan sert govde hareketi ---------------------
    def point(self, node):
        """Dugumun dinlenme pozundaki konumu (prefab koku ustu = kamera uzayi). Prefab pozu
        klibin t=0 pozuyla birebir ayni (olculdu)."""
        return self.rig.world(node, 0.0)[:3, 3].copy()

    def apply_world_delta(self, dfun, reset_to_rest):
        """Silahi, orijinal hareketinin USTUNE kamera uzayinda dfun(t) (4x4 sert govde) kadar
        oynatir; silah kanallarini yazar. Kollar sonra follow() ile ayni farki alir.
        reset_to_rest: yazarin silah hareketini birakip dinlenme pozundan basla."""
        rig, gun = self.rig, self.gun
        Pg = rig.world(rig.nodes[gun]["parent"], 0.0)
        Pg_inv = np.linalg.inv(Pg)
        gp, ge = self.chans[(gun, "pos")], self.chans.get((gun, "euler"))
        if reset_to_rest:
            for c3 in (gp, ge):
                for c in (c3 or {}).values():
                    c.orig = [c.orig[0]] * self.n
        rest_R = fk.quat_mat(rig.nodes[gun]["rot"])
        for i, t in enumerate(self.ts):
            po = [gp[a].orig[i] for a in "xyz"]
            if ge:
                eo = [ge[a].orig[i] for a in "xyz"]
                Go = trs_mat(po, eul=eo)
            else:
                Go = trs_mat(po, rot=rest_R)
            Gn = (Pg_inv @ dfun(t) @ Pg) @ Go
            for k, a in enumerate("xyz"):
                gp[a].dense[i] = Gn[k, 3]
            if ge:
                eu = fk.euler_from_mat(Gn[:3, :3], eo)
                for k, a in enumerate("xyz"):
                    ge[a].dense[i] = eu[k]
            elif np.abs(Gn[:3, :3] - Go[:3, :3]).max() > 1e-6:
                raise SystemExit("Bu silahin klibinde euler kanali yok: sadece oteleme verilebilir")
        self.mark(gun, "pos")
        if ge:
            self.mark(gun, "euler")

    # ---- sert govde takibi -------------------------------------------------
    def follow(self):
        """Silahin (orijinale gore) yaptigi ekstra hareketi kollara da uygular."""
        rig, gun = self.rig, self.gun
        Pg = rig.world(rig.nodes[gun]["parent"], 0.0)
        Pa = rig.world("Game_engine", 0.0)
        Pg_inv, Pa_inv = np.linalg.inv(Pg), np.linalg.inv(Pa)

        def series(path, kind):
            c3 = self.chans.get((path, kind))
            return c3 if c3 else None

        def trs(pos, eul):
            M = np.eye(4)
            M[:3, :3] = fk.euler_mat(*eul)
            M[:3, 3] = pos
            return M

        gp, ge = series(self.gun, "pos"), series(self.gun, "euler")
        rest_R = fk.quat_mat(rig.nodes[gun]["rot"])
        rest_p = rig.nodes[gun]["pos"]

        def gun_mat(i, new):
            pos = [(c.dense if new else c.orig)[i] for c in (gp["x"], gp["y"], gp["z"])] if gp else rest_p
            if ge:
                return trs(pos, [(c.dense if new else c.orig)[i] for c in (ge["x"], ge["y"], ge["z"])])
            M = np.eye(4)
            M[:3, :3] = rest_R
            M[:3, 3] = pos
            return M

        arms = []
        for p in ARM_NODES:
            ap, ae = series(p, "pos"), series(p, "euler")
            if ap is not None:
                arms.append((p, ap, ae))

        prev = {p: None for p, _, _ in arms}
        maxrot = 0.0
        for i in range(self.n):
            Gn, Go = gun_mat(i, True), gun_mat(i, False)
            D = Pg @ Gn @ np.linalg.inv(Go) @ Pg_inv          # dunya uzayinda sert fark
            Da = Pa_inv @ D @ Pa                               # Game_engine yerel uzayinda
            Rd = Da[:3, :3]
            maxrot = max(maxrot, math.degrees(math.acos(max(-1, min(1, (np.trace(Rd) - 1) / 2)))))
            for p, ap, ae in arms:
                po = [ap["x"].orig[i], ap["y"].orig[i], ap["z"].orig[i]]
                if ae is not None:
                    eo = [ae["x"].orig[i], ae["y"].orig[i], ae["z"].orig[i]]
                    Lo = trs(po, eo)
                else:
                    Lo = np.eye(4)
                    Lo[:3, 3] = po
                Ln = Da @ Lo
                for a, axn in enumerate("xyz"):
                    ap[axn].dense[i] = Ln[a, 3]
                if ae is not None:
                    eu = fk.euler_from_mat(Ln[:3, :3], [ae["x"].orig[i], ae["y"].orig[i], ae["z"].orig[i]])
                    for a, axn in enumerate("xyz"):
                        ae[axn].dense[i] = eu[a]
                else:
                    pass
        for p, ap, ae in arms:
            self.mark(p, "pos")
            if ae is not None:
                self.mark(p, "euler")
        # euler kanali olmayan kollar icin donus farki ihmal edilebilir olmali
        for p, ap, ae in arms:
            if ae is None and maxrot > 0.05:
                print("UYARI: %s icin euler kanali yok ama silah donusu %.2f derece" % (p, maxrot))
        return maxrot


# ------------------------------------------------------------- klip tarifleri
# AYARLAR (v4 ates tepmesi). Hepsi KAMERA UZAYINDA (+z ileri, +y yukari, metre/derece).
# v2/v3'te yazarin tepme pozunu carpanla buyuttugum icin silah ters yone (one/asagi) firliyordu:
# yazarin orijinalinde oteleme ve donme birbirini dengeliyordu, carpanlar bu dengeyi bozdu.
MAGNUM_BACK = 0.014         # m, geri (-z)
MAGNUM_UP = 0.002           # m, yukari
MAGNUM_PITCH = 4.0          # derece, namlu yukari (eller arasindaki noktadan doner)
MAGNUM_T_MOVE = dict(ta=0.055, tau=0.050)    # oteleme: tepeye cikis / oturma suresi (s)
MAGNUM_T_PITCH = dict(ta=0.070, tau=0.062)   # donme biraz gec cikar, biraz gec oturur

SNIPER_SPEED = 1.35         # Sniper.controller'daki AtesEt hizi (sureler GERCEK saniye)
SNIPER_BACK = 0.024         # m, geri (-z)  - Sniper klibinde euler kanali yok: sadece oteleme
SNIPER_UP = 0.006           # m, yukari
SNIPER_T_MOVE = dict(ta=0.055, tau=0.050)    # gercek saniye; sürgü cekisi baslamadan (0.2 sn) oturur
SNIPER_REACH_DELAY = 0.05   # klip sn: sag el tepme oturmadan surguye uzanmasin
SNIPER_REACH_END = 0.275    # klip sn: sag el yine de sürgüye tam bu ana kadar ulasir
SNIPER_END_STRETCH = 0.20   # klip sn: sürgü kapandiktan sonra elin tutamaga donus suresi
JOLT_SCALE = 0.25           # sarjor sarsintilarinin v2'ye orani


def breath_shape(u):
    """0..1 periyot -> 0..1: hizli nefes alma, kisa tutma, yavas verme. Uclarda egim 0."""
    u = u % 1.0
    if u < 0.40:
        return 0.5 - 0.5 * math.cos(math.pi * u / 0.40)
    if u < 0.48:
        return 1.0
    return 0.5 + 0.5 * math.cos(math.pi * (u - 0.48) / 0.52)


def make_breath(period, dy, dz, dx, dy2):
    """Iki nefes + bir yavas yan salinim = dongu uzunlugu 2*period. Ikinci nefes ilkinden biraz
    kucuk (dogal duzensizlik). Hepsi t=0'da 0'dan baslar, dongu kusursuz kapanir."""
    L = 2 * period

    def breath(t, lag=0.0):
        tt = (t - lag) % L
        amp = 1.0 if tt < period else 0.80
        return breath_shape(tt / period) * amp

    z0 = breath(0.0, 0.30)          # ileri-geri bileseni biraz gecikmeli; t=0'da tam 0 olsun

    def fn(t):
        return (dx * math.sin(2 * math.pi * t / L),
                dy * breath(t) + dy2 * math.sin(2 * math.pi * 3 * t / L),
                dz * (breath(t, 0.30) - z0))
    return fn, L


def magnum_breath(cx):
    fn, _ = make_breath(period=4.0, dy=0.0022, dz=0.0012, dx=0.0008, dy2=0.00035)
    cx.translate_world(fn)


def sniper_breath(cx):
    fn, _ = make_breath(period=4.5, dy=0.0018, dz=0.0009, dx=0.0006, dy2=0.0003)
    cx.translate_world(fn)


def magnum_fire(cx):
    # v4: yazarin tepme pozunu birakip tepmeyi kamera uzayinda sifirdan tasarliyoruz:
    # silah + eller tek sert govde olarak GERI (-z) ve biraz yukari gider, namlu eller
    # arasindaki noktadan yukari doner (burun yukari), sonra asmasiz oturur.
    pivot = 0.5 * (cx.point("Game_engine/lowerarm_l.001/hand_l") + cx.point("Game_engine/lowerarm_r.001/hand_r"))

    def dfun(t):
        em, ep = kick_env(t, **MAGNUM_T_MOVE), kick_env(t, **MAGNUM_T_PITCH)
        R = rot_x_mat(-MAGNUM_PITCH * ep)       # Unity: +x donusu burnu asagi indirir -> burun yukari = eksi
        M = np.eye(4)
        M[:3, :3] = R
        M[:3, 3] = pivot - R @ pivot + np.array([0.0, MAGNUM_UP * em, -MAGNUM_BACK * em])
        return M

    cx.apply_world_delta(dfun, reset_to_rest=True)
    for p in ARM_NODES:               # yazarin kol-pozlarini birakip dinlenme pozundan basla
        for kind in ("pos", "euler"):
            for c in cx.chans.get((p, kind), {}).values():
                v0 = c.orig[0]
                c.orig = [v0] * cx.n
                c.dense = list(c.orig)
    cx.follow()


SNIPER_BOLT_CLOSED = 52.0 / 60.0   # orijinal klipte sürgünün kapandigi an (klip sn)


def sniper_reach_warp(t):
    """Sag elin sürgüye uzanmasi icin zaman haritasi (klip zamani -> orijinal zaman):
    [0, DELAY] el tutamakta bekler (tepme oturur), [DELAY, REACH_END] uzanma sikistirilarak
    oynar (Hermite, egim 0 -> 1), sonrasi orijinalle ayni: sürgü/kovan/mermi senkronu bozulmaz."""
    d, a1 = SNIPER_REACH_DELAY, SNIPER_REACH_END
    if t <= d:
        return 0.0
    if t >= a1:
        return t
    h = a1 - d
    u = (t - d) / h
    return a1 * (-2 * u ** 3 + 3 * u ** 2) + h * (u ** 3 - u ** 2)


def sniper_fire(cx):
    # v4: (1) sag el tepme oturana kadar bekler, sürgüye biraz hizli uzanir; (2) sürgü kapandiktan
    # sonra orijinaldeki 3 karelik ani dusus yerine sag kol kemikleri dinlenme pozuna tek bir
    # yumusak gecisle doner (clip sonunda tam dinlenme pozu); (3) tum silah + kollar kamera
    # uzayinda geri/yukari tepme alir (sadece oteleme: bu klipte silah ve kollarda euler kanali
    # yok), tepme sürgü koreografisinin USTUNE biner.
    e0 = SNIPER_BOLT_CLOSED
    for p in ("Game_engine/clavicle_r", "Game_engine/lowerarm_r.001"):
        for kind in ("pos", "euler"):
            for c in cx.chans.get((p, kind), {}).values():
                rest = c.orig[0]
                at_close = hermite(c.keys, e0)
                series = []
                for t in cx.ts:
                    if t <= e0:
                        series.append(hermite(c.keys, sniper_reach_warp(t)))
                    else:
                        s = smoothstep((t - e0) / SNIPER_END_STRETCH)
                        series.append(at_close * (1 - s) + rest * s)
                c.orig = series
                c.dense = list(series)

    s = SNIPER_SPEED
    prm = dict(ta=SNIPER_T_MOVE["ta"] * s, tau=SNIPER_T_MOVE["tau"] * s)   # gercek sn -> klip sn

    def dfun(t):
        e = kick_env(t, **prm)
        M = np.eye(4)
        M[:3, 3] = [0.0, SNIPER_UP * e, -SNIPER_BACK * e]
        return M

    cx.apply_world_delta(dfun, reset_to_rest=False)
    cx.follow()


def magnum_reload(cx):
    gun = cx.gun
    cx.spring_chan(gun, lead=0.05, omega=18.0, zeta=0.80)     # silah govdesi: kollar D ile izler (v3: daha az gecikme/asma)
    cx.hand_springs()

    g5 = cx.ch("Silah/gun_complete_v2/group5", "euler", "z")
    base = g5.orig
    out = []
    # Acilis: yavaslayarak degil, mentese sinirina CARPARAK durur ve biraz geri sekip oturur.
    t_open0, v_open0, speed = 0.6833, base[int(round(0.6833 * HZ))], 250.0
    t_hit = t_open0 + (90.0 - v_open0) / speed
    # Kapanis: orijinal zamanlamayla (icerideki kovan/mermi nesneleri ayni cizelgeyi izliyor)
    # ama sona dogru YAVASLAMAK yerine hizlanip 2.5'te kilitlenir.
    t_c0, t_c1 = 2.2167, 2.5
    v_c0 = base[int(round(t_c0 * HZ))]
    for i, t in enumerate(cx.ts):
        v = base[i]
        if t_open0 <= t < t_hit:
            v = v_open0 + speed * (t - t_open0)
        elif t_hit <= t < 2.0167:
            v = 90.0 + damped(t, t_hit, -5.0, 0.06, 0.18) + (base[i] - 90.0)
        elif t_c0 <= t < t_c1:
            u = (t - t_c0) / (t_c1 - t_c0)
            v = v_c0 * (1 - u ** 1.3)
        elif t >= t_c1:
            v = damped(t, t_c1, 1.5, 0.04, 0.10)
        out.append(v)
    g5.dense = out
    cx.mark(g5.path, g5.kind)

    s = JOLT_SCALE
    cx.jolt(gun, {("euler", "x"): -1.0 * s, ("pos", "z"): -0.0015 * s}, t_hit, 0.07, 0.16)
    # v3: kapanista silah sarsintisi KALDIRILDI (kullanici: "garip, anlamsiz yukari-asagi hareket").
    # Sadece yatagin kendi kucuk geri sekmesi (asagida g5) kaliyor.
    cx.follow()


def sniper_reload(cx):
    cx.hand_springs()
    gun = cx.gun
    # Sol kolun bu klipte kanali yok (yerinde duruyor); sarsintilari kucuk tutuyoruz ki
    # sol el on tutacaktan gozle gorulur sekilde kaymasin. Sag kol silahla birlikte sarsilir.
    s = 0.5   # v3: v2'nin yarisi
    cx.jolt(gun, {("pos", "z"): 0.0020 * s, ("pos", "y"): -0.0008 * s}, 0.60, 0.08, 0.17)
    cx.jolt(gun, {("pos", "z"): -0.0030 * s, ("pos", "y"): -0.0013 * s, ("euler", "x"): 0.9 * s}, 4.05, 0.08, 0.16)
    cx.follow()


CLIPS = {"magnum_fire": magnum_fire, "magnum_reload": magnum_reload,
         "sniper_fire": sniper_fire, "sniper_reload": sniper_reload,
         "magnum_breath": magnum_breath, "sniper_breath": sniper_breath}
BREATH_T = {"magnum_breath": 8.0, "sniper_breath": 9.0}   # 2 nefes = dongu uzunlugu
# Klip uzunlugu degisenler (m_StopTime yeniden yazilir). Sniper ates: orijinal 0.9167 -> 1.0667.
# Sniper.controller'daki AtesEt cikis zamani (m_ExitTime) buna gore 0.93 olmali.
CLIP_T = {"sniper_fire": 64.0 / 60.0}


# ------------------------------------------------------- anahtar sadelestirme
def slopes_at(vals, i):
    n = len(vals)
    if i == 0:
        s = (-3 * vals[0] + 4 * vals[1] - vals[2]) / (2 * DT) if n > 2 else (vals[1] - vals[0]) / DT
        return s, s
    if i == n - 1:
        s = (3 * vals[i] - 4 * vals[i - 1] + vals[i - 2]) / (2 * DT) if n > 2 else (vals[i] - vals[i - 1]) / DT
        return s, s
    if i == 1 or i == n - 2:
        c = (vals[i + 1] - vals[i - 1]) / (2 * DT)
        return c, c
    s_in = (3 * vals[i] - 4 * vals[i - 1] + vals[i - 2]) / (2 * DT)
    s_out = (-3 * vals[i] + 4 * vals[i + 1] - vals[i + 2]) / (2 * DT)
    if abs(s_in - s_out) < 0.15 * max(abs(s_in), abs(s_out), 1e-9) + 1e-4:
        m = (s_in + s_out) / 2
        return m, m
    return s_in, s_out


def simplify(cols, tols, periodic=False):
    n = len(cols[0])
    sl = [[slopes_at(col, i) for i in range(n)] for col in cols]
    if periodic:   # dongu klibi: bas ve son egim ayni olmali (kusursuz dikis)
        for c in range(len(cols)):
            m = (sl[c][0][1] + sl[c][n - 1][0]) / 2
            sl[c][0] = (m, m)
            sl[c][n - 1] = (m, m)
    keep = {0, n - 1}
    stack = [(0, n - 1)]
    while stack:
        i, j = stack.pop()
        if j - i < 2:
            continue
        worst, wk = 0.0, None
        h = (j - i) * DT
        for k in range(i + 1, j):
            u = (k - i) / (j - i)
            u2, u3 = u * u, u * u * u
            err = 0.0
            for c, col in enumerate(cols):
                m0 = sl[c][i][1] * h
                m1 = sl[c][j][0] * h
                hv = ((2 * u3 - 3 * u2 + 1) * col[i] + (u3 - 2 * u2 + u) * m0
                      + (-2 * u3 + 3 * u2) * col[j] + (u3 - u2) * m1)
                err = max(err, abs(hv - col[k]) / tols[c])
            if err > worst:
                worst, wk = err, k
        if worst > 1.0:
            keep.add(wk)
            stack.append((i, wk))
            stack.append((wk, j))
    return sorted(keep), sl


def make_keys(idx, sl, cols, vector):
    keys = []
    for i in idx:
        if vector:
            keys.append({"time": i * DT, "value": [col[i] for col in cols],
                         "inSlope": [sl[c][i][0] for c in range(3)],
                         "outSlope": [sl[c][i][1] for c in range(3)],
                         "tangentMode": 0, "weightedMode": 0,
                         "inWeight": [0.33333334] * 3, "outWeight": [0.33333334] * 3})
        else:
            keys.append({"time": i * DT, "value": cols[0][i],
                         "inSlope": sl[0][i][0], "outSlope": sl[0][i][1],
                         "tangentMode": 0, "weightedMode": 0,
                         "inWeight": 0.33333334, "outWeight": 0.33333334})
    return keys


# ----------------------------------------------------------------------- ana
def fmt_t(v):
    return ("%.7f" % v).rstrip("0").rstrip(".")


def main():
    name, src, dst, weapon = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
    plot = sys.argv[5] if len(sys.argv) > 5 else None
    lines, crlf = A.load(src)
    T = [float(l.split(":")[1]) for l in lines if l.strip().startswith("m_StopTime:")][0]
    if name in BREATH_T or name in CLIP_T:
        T = BREATH_T.get(name) or CLIP_T[name]
        lines =[("    m_StopTime: %s" % fmt_t(T)) if l.strip().startswith("m_StopTime:") else l for l in lines]

    es, ee = A.find_section(lines, "m_EditorCurves")
    editor = A.parse_curves(lines, es, ee, scalar=True)
    ps, pe = A.find_section(lines, "m_PositionCurves")
    pos_rt = A.parse_curves(lines, ps, pe, scalar=False)
    us, ue = A.find_section(lines, "m_EulerCurves")
    eul_rt = A.parse_curves(lines, us, ue, scalar=False)
    rs, re_ = A.find_section(lines, "m_RotationCurves")
    assert re_ == rs + 1, "quaternion donus egrileri var, desteklenmiyor"

    chans = {}
    for c in editor:
        attr = c["attribute"] or ""
        if attr.startswith(POS_ATTR + "."):
            kind, axis = "pos", attr.split(".")[1]
        elif attr.startswith(EUL_ATTR + "."):
            kind, axis = "euler", attr.split(".")[1]
        else:
            continue
        chans.setdefault((c["path"], kind), {})[axis] = Chan(c["path"], kind, axis, c["keys"])
    chans = {k: v for k, v in chans.items() if len(v) == 3}

    cx = Ctx(weapon, T, chans)
    CLIPS[name](cx)
    changed = cx.changed

    new_keys = {}
    total_old = total_new = 0
    for (path, kind) in sorted(changed):
        c3 = chans[(path, kind)]
        cols = [c3[a].dense for a in "xyz"]
        tol = 1e-5 if kind == "pos" else 0.012
        idx, sl = simplify(cols, [tol] * 3, periodic=name in BREATH_T)
        new_keys[(path, kind)] = (idx, sl, cols)
        total_new += len(idx)
        total_old += max(len(c3[a].keys) for a in "xyz")

    for c in editor:
        attr = c["attribute"] or ""
        kind = "pos" if attr.startswith(POS_ATTR + ".") else "euler" if attr.startswith(EUL_ATTR + ".") else None
        if kind is None or (c["path"], kind) not in new_keys:
            continue
        idx, sl, cols = new_keys[(c["path"], kind)]
        axis = "xyz".index(attr.split(".")[1])
        c["keys"] = make_keys(idx, [sl[axis]], [cols[axis]], vector=False)
        c["dirty"] = True
    for sec, kind in ((pos_rt, "pos"), (eul_rt, "euler")):
        for c in sec:
            if (c["path"], kind) in new_keys:
                idx, sl, cols = new_keys[(c["path"], kind)]
                c["keys"] = make_keys(idx, sl, cols, vector=True)
                c["dirty"] = True

    def rebuild(section_name, curves, s, e):
        if not curves:                      # bos bolum: orijinal gibi "[]" kalsin
            return s, e, lines[s:e]
        body = []
        for c in curves:
            body += A.render_item(c) if c.get("dirty") else lines[c["start"]:c["end"]]
        return s, e, ["  %s:" % section_name] + body

    repl = [rebuild("m_EditorCurves", editor, es, ee),
            rebuild("m_PositionCurves", pos_rt, ps, pe),
            rebuild("m_EulerCurves", eul_rt, us, ue)]
    repl.sort(key=lambda r: -r[0])
    out = list(lines)
    for s, e, new in repl:
        out[s:e] = new
    base = dst.replace("\\", "/").split("/")[-1].rsplit(".", 1)[0]
    for i, l in enumerate(out):
        if l.startswith("  m_Name: "):
            out[i] = "  m_Name: " + base
            break
    open(dst, "w", encoding="utf-8", newline="").write(("\r\n" if crlf else "\n").join(out))
    print("%s: %d kanal-grubu degisti, anahtar %d -> %d, T=%.4f" % (name, len(changed), total_old, total_new, T))

    if plot:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        want = [w for w in os.environ.get("PLOTSEL", "").split(",") if w]
        allk = sorted(changed)
        sel = [k for k in allk if any(w == "%s %s" % (k[0].split("/")[-1], k[1]) for w in want)] if want else allk[:12]
        rows = (len(sel) + 2) // 3
        fig, axs = plt.subplots(rows, 3, figsize=(15, 3.2 * rows), squeeze=False)
        for ax, (path, kind) in zip(axs.flat, sel):
            c3 = chans[(path, kind)]
            for a, col in zip("xyz", "rgb"):
                ax.plot(cx.ts, c3[a].orig, col + "--", lw=0.8, alpha=0.5)
                ax.plot(cx.ts, c3[a].dense, col + "-", lw=1.2)
            ax.set_title("%s %s" % (path.split("/")[-1], kind), fontsize=9)
        fig.tight_layout()
        fig.savefig(plot, dpi=70)


if __name__ == "__main__":
    main()
