# -*- coding: utf-8 -*-
# 02.12 mermi kutusu etiketi: SiluetCek'in yandan cektigi silah karelerinden SABLON BOYASI siluet (beyaz + alfa, oyunda kemik rengine boyanir).
#   - namlu yataya alinir (namlu_aci.py olcusu), ahsap / metal ayrimi isikli kareden: ahsap biraz soluk (iki tonlu sablon),
#     aralarinda sablon kopru boslugu; boya hafif dalgali, kenarda sprey tasmasi. Harici kutuphane yok (PIL + numpy).
# python siluet_isle.py <siluet klasoru> <proje kok> [--onizleme <klasor>]
import hashlib, io, math, os, sys
import numpy as np
from PIL import Image, ImageFilter

kl, kok = sys.argv[1], sys.argv[2]
onz = sys.argv[sys.argv.index("--onizleme") + 1] if "--onizleme" in sys.argv else None
# namlu egimi (derece, saat yonu tersi); magnumda olcu govdeyi de katiyor, namlu ust cizgisine gore elle
ACI = {"keles": 5.4, "pompali": 4.8, "magnum": 16.5, "sniper": 0.8}
SON_EN = 1024
AHSAP_TON = 0.64
hedef = os.path.join(kok, "Assets", "Resources", "Arayuz", "Siluet")
os.makedirs(hedef, exist_ok=True)


def f32(im):
    return np.asarray(im, dtype=np.float32) / 255.0


def pil(a):
    return Image.fromarray(np.clip(a * 255.0 + 0.5, 0, 255).astype(np.uint8), "L")


def bulanik(a, r):
    return f32(pil(a).filter(ImageFilter.GaussianBlur(r)))


def kutu(a, r):
    return f32(pil(a).filter(ImageFilter.BoxBlur(r)))


def gurultu(h, w, olcek, tohum):
    rs = np.random.RandomState(tohum)
    k = rs.rand(max(2, h // olcek + 2), max(2, w // olcek + 2)).astype(np.float32)
    return f32(pil(k).resize((w, h), Image.BICUBIC))


def isle(ad, tohum):
    maske = Image.open(os.path.join(kl, ad + "_maske.png")).convert("L")
    # ahsap / metal ayrimi isiksiz renkten (isikli karede parlama ahsabi metal gosteriyordu)
    isikli = Image.open(os.path.join(kl, ad + "_albedo.png")).convert("RGB")
    a = ACI[ad]
    maske = maske.rotate(a, resample=Image.BICUBIC, expand=True)
    isikli = isikli.rotate(a, resample=Image.BICUBIC, expand=True)
    M = f32(maske)
    I = f32(isikli)
    h, w = M.shape
    R, G, B = I[..., 0], I[..., 1], I[..., 2]
    ic = M > 0.5
    # ahsap: kahve (kirmizi baskin, yesil kirmizinin %72'sinden az); altin isleme (daha sari) metal sayilir
    ahsap = (ic & (R > B * 1.35 + 0.02) & (G < R * 0.72) & (R > 0.10)).astype(np.float32)
    # doku gurultusu gitsin: yumusat + esik, kucuk adacik kalmasin
    ahsap = (bulanik(ahsap, 6) > 0.5).astype(np.float32)
    ahsap = (bulanik(ahsap, 10) > 0.5).astype(np.float32) * ic
    uzun = max(w, h)
    # ahsabin pah / kenar parlakligi metal gibi gorunuyor: hem arka plana hem ahsaba yakin dar serit ahsaptir
    k = max(4, int(round(uzun * 0.012)))
    arka = 1.0 - ic.astype(np.float32)
    serit = ic & (ahsap < 0.5) & (kutu(arka, k) > 0.02) & (kutu(ahsap, k) > 0.02)
    ahsap = np.maximum(ahsap, serit.astype(np.float32))
    ahsap = (bulanik(ahsap, 4) > 0.5).astype(np.float32) * ic
    metal = ic.astype(np.float32) * (1.0 - ahsap)
    metal = (bulanik(metal, 6) > 0.5).astype(np.float32)
    metal = (bulanik(metal, 10) > 0.5).astype(np.float32) * ic
    r = max(3, int(round(uzun * 0.0042)))
    # sablon kopru boslugu: SADECE ahsapla metalin bulustugu yer, dis kenara degmeden (koprulu sablon gibi)
    ic_uzak = kutu(arka, int(r * 1.6)) < 0.01
    sinir = ((kutu(ahsap, r) > 0.05) & (kutu(metal, r) > 0.05) & ic & ic_uzak).astype(np.float32)
    # cok kisa kirintilar kalmasin
    sinir = (bulanik(sinir, 2.0) > 0.35).astype(np.float32)
    # 02.12 deneme: kisa kopru bosluklari murekkep karalamasi gibi duruyordu, iki ton ayrimi yetiyor (--bosluk ile acilir)
    bosluk = bulanik(sinir, 1.2) if "--bosluk" in sys.argv else np.zeros_like(sinir)
    # kenar seridi ahsap tonunu alsin
    ahsap_ton = (bulanik(ahsap, 4) > 0.2).astype(np.float32)
    ton = 1.0 - (1.0 - AHSAP_TON) * bulanik(ahsap_ton, 1.5)
    A = M * (1.0 - bosluk) * ton
    # boya: hafif dalga + ince puruz + seyrek, hafif asinma
    dalga = 0.93 + 0.07 * gurultu(h, w, 120, tohum)
    puruz = 0.94 + 0.06 * gurultu(h, w, 5, tohum + 1)
    leke = gurultu(h, w, 18, tohum + 2)
    asinma = 1.0 - 0.15 * np.clip((leke - 0.84) / 0.1, 0.0, 1.0)
    A = A * dalga * puruz * asinma
    # sprey tasmasi: kenarda soluk hale + seyrek zerre
    hale = bulanik(M, uzun * 0.004) * 0.16
    rs = np.random.RandomState(tohum + 3)
    zerre = (rs.rand(h, w) < 0.035).astype(np.float32) * (bulanik(M, uzun * 0.006) > 0.04) * (M < 0.05) * rs.uniform(0.18, 0.4, (h, w)).astype(np.float32)
    A = np.maximum(A, np.maximum(hale * (M < 0.5), zerre))
    A = np.clip(A, 0.0, 1.0)
    # kirp + pay
    ys, xs = np.nonzero(A > 0.02)
    p = int(uzun * 0.015)
    y0, y1 = max(0, ys.min() - p), min(h, ys.max() + p + 1)
    x0, x1 = max(0, xs.min() - p), min(w, xs.max() + p + 1)
    A = A[y0:y1, x0:x1]
    alfa = pil(A)
    son_boy = max(8, int(round(SON_EN * A.shape[0] / A.shape[1])))
    alfa = alfa.resize((SON_EN, son_boy), Image.LANCZOS)
    beyaz = Image.new("L", alfa.size, 255)
    out = Image.merge("RGBA", (beyaz, beyaz, beyaz, alfa))
    yol = os.path.join(hedef, "siluet_" + ad + ".png")
    out.save(yol, optimize=True)
    meta(yol, "siluet_" + ad)
    print("%-8s aci %.1f  %dx%d  ahsap %%%.0f  bosluk %%%.1f  -> %s" % (ad, a, SON_EN, son_boy, 100 * ahsap.sum() / max(1, ic.sum()), 100 * sinir.sum() / max(1, ic.sum()), yol))
    return out


def guid(ad):
    return hashlib.md5(("Protectthezone/Arayuz/Siluet/" + ad).encode("utf-8")).hexdigest()


META = """fileFormatVersion: 2
guid: %s
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 2
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 1024
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 2
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: %s
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

KLASOR_META = """fileFormatVersion: 2
guid: %s
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def meta(yol, ad):
    m = yol + ".meta"
    if os.path.exists(m):
        return
    sid = hashlib.md5(("sprite/" + ad).encode("utf-8")).hexdigest()
    io.open(m, "w", encoding="utf-8", newline="\n").write(META % (guid(ad), sid))


km = hedef + ".meta"
if not os.path.exists(km):
    io.open(km, "w", encoding="utf-8", newline="\n").write(KLASOR_META % guid("klasor"))

sonuc = {}
for i, ad in enumerate(["keles", "pompali", "magnum", "sniper"]):
    sonuc[ad] = isle(ad, 1202 + 17 * i)

if onz:
    # onizleme: koyu levha uzerinde kemik rengi, oyundaki boyutlarda (1024 / 264 / 132 / 44 px)
    os.makedirs(onz, exist_ok=True)
    levha = np.array([0.05, 0.06, 0.065]) * 255
    kemik = np.array([0.80, 0.76, 0.66]) * 255
    satirlar = []
    for ad, im in sonuc.items():
        for en in (1024, 264, 132, 44):
            k = im.resize((en, max(4, int(round(im.size[1] * en / im.size[0])))), Image.LANCZOS)
            a = np.asarray(k.getchannel("A"), dtype=np.float32)[..., None] / 255.0
            rgb = levha * (1 - a) + kemik * a
            satirlar.append(Image.fromarray(rgb.astype(np.uint8), "RGB"))
    W = 1024 + 264 + 132 + 44 + 5 * 16
    H = sum(max(s.size[1] for s in satirlar[i:i + 4]) + 16 for i in range(0, len(satirlar), 4)) + 16
    sayfa = Image.new("RGB", (W, H), tuple(int(c) for c in levha))
    y = 16
    for i in range(0, len(satirlar), 4):
        x = 16
        for s in satirlar[i:i + 4]:
            sayfa.paste(s, (x, y))
            x += s.size[0] + 16
        y += max(s.size[1] for s in satirlar[i:i + 4]) + 16
    sayfa.save(os.path.join(onz, "siluet_sayfa.png"))
    print("onizleme:", os.path.join(onz, "siluet_sayfa.png"))
