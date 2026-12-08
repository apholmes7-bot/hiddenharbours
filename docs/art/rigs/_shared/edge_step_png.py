"""The stepped outer edge (ADR 0031) for the Python sprite scripts: hands a PIL image to edgeStepSheet.cjs
(which applies edgeStep.js, the one place the rule lives) and returns the stepped image. Needs node on PATH.

    import edge_step_png
    img = edge_step_png.step(img, ["#543823"], ring="all")

keys: the outline colour(s) the script drew. ring "touch" steps only key pixels touching the fill (a flood
ring); "all" steps every key pixel (a drawn outline colour, inner separators included).
"""
import os
import subprocess
import tempfile

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SHEET = os.path.join(HERE, "edgeStepSheet.cjs")


def hex_of(rgb):
    return "#%02x%02x%02x" % tuple(rgb[:3])


def step(img, keys, ring="touch"):
    keys = [k if isinstance(k, str) else hex_of(k) for k in keys]
    fd, path = tempfile.mkstemp(suffix=".png")
    os.close(fd)
    try:
        img.convert("RGBA").save(path)
        subprocess.run(["node", SHEET, path, path, "--cells=whole", "--ring=" + ring, "--key=" + ",".join(keys)],
                       check=True, stdout=subprocess.DEVNULL, stdin=subprocess.DEVNULL)
        with Image.open(path) as out:
            return out.convert("RGBA").copy()
    finally:
        os.remove(path)
