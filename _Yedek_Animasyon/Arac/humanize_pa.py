"""Ak47 ve Pompali klipleri icin (humanize.py'nin Ak/Pompali surumu). Orijinal .anim'i OKUR,
yeni .anim YAZAR (orijinale dokunmaz). Tum yardimcilar humanize.py'den gelir (spring, kick_env,
follow, simplify...). Tasarim kurali ayni: silaha uygulanan her ek hareket kollara da SERT GOVDE
olarak uygulanir (eller silahtan kopmaz) ve YENI KANAL EKLENMEZ - sadece orijinal klipte zaten
bulunan kanallar yeniden yazilir (Unity'nin kanal baglama tablosu degismesin).

Kullanim:  python humanize_pa.py <clip> <girdi.anim> <cikti.anim> <Ak47|Pompali> [plot.png]
clip: ak_breath | ak_reload | pompali_breath | pompali_fire | pompali_reload

Ak47 notu: Ak47'nin ateş tepmesi animasyonla degil KODLA (Ak47.cs LateUpdate); AtesEt.anim kullanilmiyor.
"""
import math
import os
import sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import humanize as H
import fk
from humanize import (hermite, smoothstep, kick_env, rot_x_mat, trs_mat, make_breath, HZ, DT)

PREFABS = H.PREFABS
POMP = '"Pompal\\u0131"'      # prefab/klip yollarinda YAML kacisli ad (tirnaklar dahil)

# --- sahne override'lari (SampleScene.unity, FPS-AK47 ornegi). Klipler prefab degerleriyle yazilmis,
# ama oyunda sahnedeki degerler gecerli. Ak47 sarjor klibi sag on kolu prefab konumuyla (x=0.0160) yazdigi
# icin R'ye basinca (Animator.Play = anlik gecis) sag el ~29 mm yana ZIPLIYORDU.
SCENE_AK_SILAH_ROT = [-0.0014439854, 0.9957088, 0.09117701, 0.015769202]      # x y z w
SCENE_AK_RFOREARM_POS_X = 0.01889
SCENE_AK_RFOREARM_ROT = [0.5654927, 0.8128017, 0.06407765, 0.12436044]        # x y z w

# --- AYARLAR (hepsi KOK/KAMERA uzayinda: +x sag, +y yukari, +z ileri; metre / derece / saniye)
AK_BREATH = dict(period=3.8, dy=0.0026, dz=0.0013, dx=0.0008, dy2=0.0003)         # dongu = 2*period
POMP_BREATH = dict(period=4.2, dy=0.0024, dz=0.0012, dx=0.0008, dy2=0.0003)
AK_SEAT_T = 1.50            # klip sn: sarjor yuvaya oturur (pCube31 1.0167 -> 1.5333 yukari girer)
AK_SEAT_DOWN = 0.0015       # m, oturma darbesinde silah asagi
AK_SEAT_BACK = 0.0010       # m, oturma darbesinde silah geri
AK_SEAT_ENV = dict(ta=0.030, tau=0.050)
POMP_PITCH = 0.0            # derece, namlu yukari (orijinal: 7.3 ama 0.28 sn'de YAVAS yukselen sinus). 3.6 -> 5.5 verilmisti;
                            # kullanici on eldeki pivottan "havaya tepmeyi" begenmedi (26.10.2026): tepme artik KODDA
                            # (Pompalı.cs LateUpdate, silah + kollar tek parca). Klip dinlenme pozunda kalir.
POMP_T_KICK = dict(ta=0.060, tau=0.060)    # tepeye cikis / kritik sonumle oturma (asmasiz)
POMP_T_END = 0.40           # bundan sonra 0.10 sn'de zarf tam sifira kapanir (klip 0.5 sn)
POMP_RELOAD_GUN = dict(lead=0.04, omega=18.0, zeta=0.85)


# -------------------------------------------------------------------------- rig
def build_rig(weapon):
    if weapon == "Ak47":
        r = fk.Rig(PREFABS + r"\FPS-AK47.prefab")
        # AK-47 modeli ic ice prefab: Silah/AK-47 birim donusumlu (FPS-AK47.prefab'taki PrefabInstance)
        r.nodes["Silah/AK-47"] = dict(pos=np.zeros(3), rot=np.array([0, 0, 0, 1.0]), scale=np.ones(3), parent="Silah")
        r.nodes["Silah"]["rot"] = np.array(SCENE_AK_SILAH_ROT)
        n = r.nodes["Game_engine/lowerarm_r.001"]
        n["pos"] = np.array([SCENE_AK_RFOREARM_POS_X, n["pos"][1], n["pos"][2]])
        n["rot"] = np.array(SCENE_AK_RFOREARM_ROT)
        return r, "Silah/AK-47"
    return fk.Rig(PREFABS + r"\Pompalı.prefab"), POMP


class PCtx(H.Ctx):
    """H.Ctx ile ayni; sadece rig/silah Ak47 ve Pompali icin kurulur."""

    def __init__(self, weapon, T, chans):
        self.weapon, self.T, self.chans = weapon, T, chans
        self.n = int(round(T * HZ)) + 1
        self.ts = [i * DT for i in range(self.n)]
        self.changed = set()
        for c3 in chans.values():
            for c in c3.values():
                c.orig = [hermite(c.keys, t) for t in self.ts]
                c.dense = list(c.orig)
        self.rig, self.gun = build_rig(weapon)

    # kok uzayi (prefab koku) -> bir dugumun YEREL konum kanali: yerel = inv(parent_lin) @ dunya_farki
    def parent_lin(self, path):
        return self.rig.world(self.rig.nodes[path]["parent"], 0.0)[:3, :3]

    def translate_rigid(self, fn, arm_roots):
        """Silah + arm_roots dugumleri: fn(t)->(dx,dy,dz) metre saf oteleme (sert govde). Her biri icin
        mevcut konum kanali gerekir; baz = klibin t=0 degeri (dinlenme pozu)."""
        for path in [self.gun] + list(arm_roots):
            c3 = self.chans.get((path, "pos"))
            if c3 is None:
                raise SystemExit("konum kanali yok: %s" % path)
            A_inv = np.linalg.inv(self.parent_lin(path))
            for a in "xyz":
                v0 = c3[a].orig[0]
                c3[a].orig = [v0] * self.n
                c3[a].dense = [v0] * self.n
            for i, t in enumerate(self.ts):
                d = A_inv @ np.array(fn(t))
                for k, a in enumerate("xyz"):
                    c3[a].dense[i] += d[k]
            self.mark(path, "pos")

    def add_gun_translation(self, fn):
        """Silahin (dense) konumuna kok uzayinda fn(t) oteleme ekler. Kollar sonra follow() ile izler."""
        c3 = self.chans[(self.gun, "pos")]
        A_inv = np.linalg.inv(self.parent_lin(self.gun))
        for i, t in enumerate(self.ts):
            d = A_inv @ np.array(fn(t))
            for k, a in enumerate("xyz"):
                c3[a].dense[i] += d[k]
        self.mark(self.gun, "pos")

    def hold_at_rest(self, paths):
        """Verilen dugumlerin tum kanallari: yazarin hareketini birak, t=0 pozuna sabitle."""
        for p in paths:
            for kind in ("pos", "euler"):
                for c in self.chans.get((p, kind), {}).values():
                    v0 = c.orig[0]
                    c.orig = [v0] * self.n
                    c.dense = list(c.orig)


# --------------------------------------------------------------------- tarifler
def ak_breath(cx):
    fn, _ = make_breath(**AK_BREATH)
    cx.translate_rigid(fn, ["Game_engine"])     # kollar Game_engine kokuyle birlikte tasinir


def pompali_breath(cx):
    fn, _ = make_breath(**POMP_BREATH)
    cx.translate_rigid(fn, ["Game_engine"])


def ak_reload(cx):
    # (1) Sag on kol: klip x'i prefab degerinden (0.0160) yaziyor, sahnedeki el ayari 0.01889. Tum klip boyunca
    #     sabit kaydirilir (yazarin goreli hareketi aynen korunur) -> R'de ziplama yok, bitiste de ayni konuma doner.
    fx = cx.chans[("Game_engine/lowerarm_r.001", "pos")]["x"]
    shift = SCENE_AK_RFOREARM_POS_X - fx.orig[0]
    fx.orig = [v + shift for v in fx.orig]
    fx.dense = list(fx.orig)
    cx.mark("Game_engine/lowerarm_r.001", "pos")

    # (2) Parmaklar/el: hafif gecikmeli yay-sonum (yumusak oturma). Kol ve sarjor kanallarina dokunulmaz.
    cx.hand_springs()

    # (3) Sarjor yuvaya oturdugunda silahta cok kucuk, asmasiz bir "tik": asagi/geri 1-1.5 mm, hizli girer yavas doner.
    def thump(t):
        e = kick_env(t - AK_SEAT_T, **AK_SEAT_ENV)
        return (0.0, -AK_SEAT_DOWN * e, -AK_SEAT_BACK * e)

    cx.add_gun_translation(thump)
    cx.follow()


def pompali_fire(cx):
    # Orijinal: silah x donusu 0.283 sn'de yavasca +7.3 derece (sinus gibi), sonra geri; konum kanali yok.
    # Yeni: ayni eksende (namlu yukari), kok noktasindan (~sol el) hizli girip asmasiz oturan tepme; sag on kol
    # silahla sert govde olarak doner (orijinal 8 derece / 1 mm goreli kayma yapiyordu).
    rig, gun = cx.rig, cx.gun
    ge = cx.chans[(gun, "euler")]
    for c in ge.values():                       # yazarin tepme pozunu birak: dinlenme pozundan basla
        c.orig = [c.orig[0]] * cx.n
    cx.hold_at_rest(["Game_engine/lowerarm_r.001"])
    Pg = rig.world(rig.nodes[gun]["parent"], 0.0)
    Pg_inv = np.linalg.inv(Pg)
    rest_p = rig.nodes[gun]["pos"]
    pivot = (Pg @ np.append(rest_p, 1.0))[:3]   # silah kokunun kok uzayindaki konumu
    for i, t in enumerate(cx.ts):
        e = kick_env(t, **POMP_T_KICK) * (1.0 - smoothstep((t - POMP_T_END) / (cx.T - POMP_T_END)))
        R = rot_x_mat(-POMP_PITCH * e)          # +x donusu burnu asagi indirir -> burun yukari = eksi
        D = np.eye(4)
        D[:3, :3] = R
        D[:3, 3] = pivot - R @ pivot
        eo = [ge[a].orig[i] for a in "xyz"]
        Go = trs_mat(rest_p, eul=eo)
        Gn = (Pg_inv @ D @ Pg) @ Go
        if np.abs(Gn[:3, 3] - rest_p).max() > 1e-6:
            raise SystemExit("silah konumu degisti: konum kanali yok")
        eu = fk.euler_from_mat(Gn[:3, :3], eo)
        for k, a in enumerate("xyz"):
            ge[a].dense[i] = eu[k]
    cx.mark(gun, "euler")
    cx.follow()


def pompali_reload(cx):
    cx.spring_chan(cx.gun, **POMP_RELOAD_GUN)     # silah govdesi: yumusak agirlik, kollar D ile izler
    cx.hand_springs()
    cx.follow()


H.Ctx = PCtx
H.CLIPS.update({"ak_breath": ak_breath, "ak_reload": ak_reload, "pompali_breath": pompali_breath,
                "pompali_fire": pompali_fire, "pompali_reload": pompali_reload})
H.BREATH_T.update({"ak_breath": 2 * AK_BREATH["period"], "pompali_breath": 2 * POMP_BREATH["period"]})

if __name__ == "__main__":
    H.main()
