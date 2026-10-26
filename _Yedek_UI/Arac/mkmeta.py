"""ui_sprites klasorundeki PNG'lere .meta yazar (mevcut bir sprite meta'sindan turetilmis sablon) ve hedef klasore kopyalar.
python mkmeta.py <ui_sprites_klasoru> <hedef_klasor>"""
import json
import os
import re
import shutil
import sys

src, dst = sys.argv[1], sys.argv[2]
TEMPLATE = open(r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets\Images\Sprite\icon_ammo.png.meta", encoding="utf-8", newline="").read()
guids = json.load(open(os.path.join(src, "guids.json")))
borders = json.load(open(os.path.join(src, "borders.json")))
os.makedirs(dst, exist_ok=True)
for name, g in guids.items():
    meta = TEMPLATE
    meta = re.sub(r"^guid: \w+", "guid: " + g, meta, flags=re.M)
    meta = re.sub(r"spriteID: \w+", "spriteID: " + g[::-1][:30] + "00", meta)
    meta = meta.replace("textureCompression: 1", "textureCompression: 0")
    b = borders.get(name)
    if b:
        meta = meta.replace("spriteBorder: {x: 0, y: 0, z: 0, w: 0}", "spriteBorder: {x: %d, y: %d, z: %d, w: %d}" % (b, b, b, b))
        meta = meta.replace("spriteMeshType: 1", "spriteMeshType: 0")
    shutil.copyfile(os.path.join(src, name + ".png"), os.path.join(dst, name + ".png"))
    open(os.path.join(dst, name + ".png.meta"), "w", encoding="utf-8", newline="").write(meta)
print("kuruldu:", len(guids), "->", dst)
