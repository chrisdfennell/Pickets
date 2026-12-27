# Pictures of the yard

Every picture in `site/yard/` is made by the scripts in this folder: no AI pictures, no downloaded models, textures or
photos. You need Blender 5.3 and Python 3 with Pillow and NumPy.

| File | What it does |
|------|--------------|
| `textures.py` | Draws what is printed on the paper, photos and record sleeves (PNG files). |
| `yard.py` | The building blocks: grass, clover, painted fences, gates, signs, lantern, file objects, light, camera. |
| `render.py` | The shots: where everything lies and what the camera sees. Renders one PNG with Cycles. |
| `finish.py` | Cuts, fades and packs the PNG files into the WebP files of the website. |
| `trail.py` | Draws the track in the grass from `track-straight-*.webp`: masks and the pressed grass they show. |
| `shoot.sh` | One shot from start to finish: `shoot.sh <shot> <day or dusk> <percent> <samples> <work folder>`. |

`site/yard/` holds only the pictures the page uses. The wallpaper behind the app pictures (`wallpaper-day.webp`) and the
track that `trail.py` cuts into a wandering line (`track-straight-*.webp`) stay in this folder. After making pictures
again, move those here and delete the ones the page doesn't name.

## Make them again

```bash
work=/c/temp/yard; mkdir -p $work
for t in day dusk; do
  for s in ground clapboard grass-edge fence-run track-straight track-left track-right track-start track-end \
           runaway-1 runaway-2 runaway-3 runaway-4 hero-phone wallpaper clothesline \
           pen-long pen-long-front pen-music pen-parcels pen-notes pen-photos \
           fence-corner gate-open loose-paper loose-folder hose gloves; do
    ./shoot.sh $s $t 100 110 $work
  done
  ./shoot.sh hero $t 100 64 $work        # 5120 x 1920, about a minute
done
py -3.14 finish.py $work ../../site/yard  # or with names at the end, for example: hero-day track
```

`shoot.sh` starts Blender through a queue script of the studio's own PC. Anywhere else, run the `blender ...
--python render.py` line in it directly. Use a small percentage and 40 samples while trying things out. The random
numbers have fixed seeds, so the same script gives the same yard.

## How the pieces fit

- All sizes count at a hero that is 2880 px wide, where the lawn below it has 391 pixels per meter. Scale every piece by
  the same factor as the hero. The `runaway-*` pictures are drawn at twice that scale.
- `ground-*` repeats in both directions. Its top left corner belongs at the hero's middle minus 1024 px, 1750 px below
  the hero's top; there the mowing stripes run on.
- `hero-foot-*` (below the hero), `hero-left-*` and `hero-right-*` (beside it, for screens wider than 2880 px) are the
  same render as the hero and fade out over the ground.
- `render.py` prints where the blank signs are (`SIGN`), the free area inside the long pen (`MARK`) and the 16:9 area of
  the sheet (`FLAT`), in percent of the picture's width and height.
