import hashlib, io, os, sys
for yol in sys.argv[1:]:
    m = yol + ".meta"
    if os.path.exists(m):
        print("var", m); continue
    g = hashlib.md5(("ptz_02_12_" + os.path.basename(yol)).encode()).hexdigest()
    io.open(m, "w", encoding="utf-8", newline="\n").write("fileFormatVersion: 2\nguid: %s\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % g)
    print("yazildi", m, g)
