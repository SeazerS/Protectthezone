import sys, glob, os
from PIL import Image
k, bas = sys.argv[1], int(sys.argv[2])
n = 0
for f in sorted(glob.glob(os.path.join(k, "f_*.jpg"))):
    if int(os.path.basename(f)[2:6]) >= bas:
        Image.new("RGB", (1920, 1080), (0, 0, 0)).save(f, quality=94); n += 1
print("siyahlanan kare:", n)
