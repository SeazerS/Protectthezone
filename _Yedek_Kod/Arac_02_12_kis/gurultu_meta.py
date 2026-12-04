# -*- coding: utf-8 -*-
# 02.12 kis: kar gurultu dokusu (dikissiz, 256x256: R buyuk lekeler, G orta / ince, B ince parilti, A 1) + sabit GUID'li .meta'lar
# (shader, hlsl, doku, klasor). Varsa .meta'ya dokunmaz. python gurultu_meta.py <proje kok>
import hashlib, io, os, sys
import numpy as np
from PIL import Image

kok = sys.argv[1]


def guid(ad):
    return hashlib.md5(("Protectthezone/Kis/" + ad).encode("utf-8")).hexdigest()


def yaz(yol, metin):
    if os.path.exists(yol):
        print("var", yol)
        return
    io.open(yol, "w", encoding="utf-8", newline="\n").write(metin)
    print("yazildi", yol)


# dikissiz gurultu: rastgele faz, frekansta yumusak sinirli genlik (ters FFT dogal olarak doseme yapar)
def dikissiz(n, merkez, genislik, tohum):
    rs = np.random.RandomState(tohum)
    fx = np.fft.fftfreq(n)[None, :]
    fy = np.fft.fftfreq(n)[:, None]
    f = np.sqrt(fx * fx + fy * fy) * n
    gen = np.exp(-((f - merkez) ** 2) / (2.0 * genislik ** 2))
    gen[0, 0] = 0
    faz = rs.uniform(0, 2 * np.pi, (n, n))
    a = np.real(np.fft.ifft2(gen * np.exp(1j * faz)))
    a = (a - a.min()) / (a.max() - a.min())
    return a


N = 256
r = dikissiz(N, 3.0, 1.6, 11)
g = 0.6 * dikissiz(N, 10.0, 4.0, 12) + 0.4 * dikissiz(N, 32.0, 10.0, 13)
b = dikissiz(N, 90.0, 30.0, 14)
for k in (r, g, b):
    k -= k.min(); k /= k.max()
img = np.stack([r, g, b, np.ones_like(r)], -1)
klasor = os.path.join(kok, "Assets", "Resources", "Kis")
os.makedirs(klasor, exist_ok=True)
doku = os.path.join(klasor, "kar_gurultu.png")
Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA").save(doku)
print("doku", doku)

yaz(klasor + ".meta", "fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid("klasor_resources_kis"))

DOKU_META = """fileFormatVersion: 2
guid: %s
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 0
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
  maxTextureSize: 256
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 2
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 0
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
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
    maxTextureSize: 256
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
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
    spriteID:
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
yaz(doku + ".meta", DOKU_META % guid("kar_gurultu"))

sh = os.path.join(kok, "Assets", "Material", "Shader")
yaz(os.path.join(sh, "KarliLit.shader.meta"), "fileFormatVersion: 2\nguid: %s\nShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid("KarliLit.shader"))
yaz(os.path.join(sh, "KarliIleri.hlsl.meta"), "fileFormatVersion: 2\nguid: %s\nShaderIncludeImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid("KarliIleri.hlsl"))
