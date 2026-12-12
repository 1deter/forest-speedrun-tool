"""Bakes the Runs tab's small island map (T-0605): the site's relief
(site/ForestSite/wwwroot/terrain/map.jpg, from the game's own terrain dump,
scripts/terrain-bake.py) cut to 192 px, as the practice Map tab shows the island (Data/MapView:
+x to the right, +z up; the author's turn of T-0341). Data/SpawnMap places
the dots on it. Run from
the repo root: python scripts/bake-spawn-map.py"""
from PIL import Image

SRC = "site/ForestSite/wwwroot/terrain/map.jpg"
OUT = "src/Assets/island-map.jpg"

im = Image.open(SRC).convert("RGB").resize((192, 192), Image.LANCZOS)
im.save(OUT, quality=82, optimize=True)
print(OUT, im.size)
