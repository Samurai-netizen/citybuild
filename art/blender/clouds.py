"""Build the sixteen CR-0018 cloud silhouettes with Blender, using the existing town palette."""
import math
import sys
from pathlib import Path

import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import lib

DEST = HERE.parents[1] / "client/CityBuilder/Assets/_Project/Art/Resources/Models/common"

# Each shoulder is (x, y, radius, crown height). Asymmetric crests keep the banks
# legible from either side. The wide bottom roll joins adjacent tiles.
PROFILES = {
    "edge": [
        [(-.32, .12, .28, .23), (-.12, .28, .28, .34), (.22, .19, .32, .28), (.34, -.14, .23, .16)],
        [(-.23, .02, .38, .32), (.22, -.04, .36, .34), (.31, .29, .21, .19)],
        [(-.36, -.20, .22, .18), (-.14, -.11, .33, .24), (.14, .03, .37, .25), (.37, .21, .25, .21)],
        [(-.31, .05, .28, .33), (.09, .27, .26, .23), (.30, -.21, .31, .35), (-.08, -.34, .18, .19)],
        [(-.23, -.16, .40, .37), (.10, .16, .32, .27), (.36, .06, .23, .17)],
        [(-.33, -.15, .26, .22), (-.19, .24, .33, .27), (.22, .26, .35, .37), (.36, -.13, .22, .25)],
    ],
    "bank": [
        [(-.26, -.05, .4, .44), (.13, .12, .48, .72), (.37, .09, .32, .68), (.23, -.33, .30, .36)],
        [(-.29, .16, .36, .64), (.05, .02, .36, .82), (.33, .18, .32, .59), (-.1, -.29, .39, .44)],
        [(-.24, -.25, .36, .42), (.26, -.16, .37, .53), (.04, .22, .43, .73)],
        [(-.34, -.05, .31, .34), (-.12, .24, .39, .47), (.20, .11, .43, .69), (.33, -.25, .28, .54)],
        [(-.05, -.04, .56, .86), (-.31, .27, .29, .4), (.30, -.23, .33, .38), (.28, .23, .28, .49)],
        [(-.24, .22, .39, .72), (.22, -.23, .40, .65), (-.26, -.27, .28, .32), (.25, .24, .27, .37)],
    ],
    "wisp": [
        [(-.16, 0, .13, .07), (.01, .01, .18, .11), (.19, .04, .10, .06)],
        [(-.13, -.06, .12, .08), (-.10, .09, .13, .10), (.07, .01, .17, .15)],
        [(-.03, .02, .16, .18), (.13, 0, .10, .09)],
        [(-.19, .01, .08, .08), (0, 0, .13, .14), (.20, -.03, .10, .10)],
    ],
}


def roll(mesh, x, y, rx, ry, height, spin):
    """Loft a flattened blue underbelly through a broad shoulder to a sunlit cap."""
    sides = 8
    first = len(mesh.verts)
    for radius, level in ((.67, 0), (1, .32), (.83, .72), (.38, .98)):
        for j in range(sides):
            angle = math.tau * j / sides + spin
            mesh.verts.append((x + rx * radius * math.cos(angle), y + ry * radius * math.sin(angle), height * level))
    mesh.faces.append(list(reversed(range(first, first + sides))))
    mesh.colors.append("metal")
    for band, color in enumerate(("metal", "foam", "smoke")):
        offset = first + band * sides
        for j in range(sides):
            a, b = offset + j, offset + (j + 1) % sides
            mesh.faces.append([a, b, b + sides, a + sides])
            mesh.colors.append(color)
    mesh.faces.append(list(range(first + 3 * sides, first + 4 * sides)))
    mesh.colors.append("smoke")


def build():
    """Export only clouds, retaining every existing model and texture."""
    lib._palette_image = bpy.data.images.load(str(HERE.parent / "textures/palette_era1.png"))
    for family, shapes in PROFILES.items():
        for number, shape in enumerate(shapes, 1):
            lib.clear_scene()
            model = lib.Model()
            if family != "wisp":
                roll(model, 0, 0, .635, .59, .16 if family == "edge" else .28, number * .21)
            for i, (x, y, r, h) in enumerate(shape):
                roll(model, x, y, r, r * (.72 if family == "wisp" else .94), h, i * .33)
            name = f"cloud_{family}_{number}"
            assert model.tris() <= 300
            root = model.to_object(name)
            # Round the light across the crests while retaining the low-poly outline.
            for face in root.data.polygons:
                face.use_smooth = True
            lib.export_fbx(root, str(DEST / (name + ".fbx")))


if __name__ == "__main__":
    build()
