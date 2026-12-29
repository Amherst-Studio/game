# Takes the large light and dark blotches out of a ground texture that repeats, so that no rows show from far away.
# python tools/ground32.py Assets/Resources/forest_leaves_02.jpg Assets/Resources/forest_leaves_32.jpg
import sys
import numpy as np
from PIL import Image, ImageFilter
source, target = sys.argv[1], sys.argv[2]
SIGMA = 34          # pixels of 1024: with a tile of 3 m everything wider than about 40 cm goes
image = Image.open(source).convert("RGB")
w, h = image.size
wide = Image.new("RGB", (w * 3, h * 3))
for i in range(3):
    for j in range(3):
        wide.paste(image, (i * w, j * h))          # the texture repeats, so does the blur
soft = wide.filter(ImageFilter.GaussianBlur(SIGMA * w / 1024)).crop((w, h, w * 2, h * 2))
a, b = np.asarray(image, float), np.asarray(soft, float)
flat = np.clip(a * (b.mean((0, 1)) / np.maximum(b, 1)), 0, 255)
Image.fromarray(flat.round().astype("uint8")).save(target, quality=93)
def patches(x):                                     # how much squares of 1/4 tile differ in brightness
    g = x.mean(2); n = 4; s = g.shape[0] // n
    return np.array([[g[j*s:(j+1)*s, i*s:(i+1)*s].mean() for i in range(n)] for j in range(n)]).std()
print("patches before %.1f after %.1f, mean %s" % (patches(a), patches(flat), flat.mean((0, 1)).round(1)))
