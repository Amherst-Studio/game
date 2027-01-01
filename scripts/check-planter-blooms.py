"""Check the shared porch atlas used by the near planter layer. Requires Pillow."""
from pathlib import Path
import re

from PIL import Image, ImageStat

ROOT = Path(__file__).resolve().parents[1] / 'Assets'
RESOURCES = ROOT / 'Resources'


def main():
    # The raw flower UVs address a 1024 square. The importer scales them
    # into the bottom left quadrant. Unscaled UVs sample sign lettering.
    importer = (ROOT / 'Editor/Props32TownImport.cs').read_text()
    assert 'Props32Town.Home+"Mum"' in importer
    assert re.search(r'uv\[i\]\s*\*=\s*\.5f', importer), 'Check porch UV scale'
    folder = RESOURCES / 'Props29/CornStalks'
    material = (folder / 'CornStalks.mat').read_text()
    guid = re.search(r'(?m)^guid: (\w+)', (folder / 'CornStalks_Base.png.meta').read_text())[1]
    assert guid in material.split('- _BaseMap:')[1].split('m_Scale:')[0]
    assert '_ALPHATEST_ON' in material and '_Cull: 0' in material and '_Cutoff: 0.45' in material
    with Image.open(folder / 'CornStalks_Base.png') as atlas:
        assert atlas.size == (2048, 2048) and atlas.mode == 'RGBA'
        assert atlas.getpixel((32, 2048 - 224))[3] == 255, 'Transparent soil'
        for i, colour in enumerate(('Gold', 'Rust', 'Purple')):
            name = 'Mum' + colour
            source = RESOURCES / 'Props32Town' / (name + '.fbx')
            assert (name + '_LOD1').encode() in source.read_bytes()
            assert 'isReadable: 1' in Path(str(source) + '.meta').read_text()
            # Tiles 8 through 10 in tools/props32/town/autumn.py.
            tile = atlas.crop((128*i, 2048-896, 128*(i+1), 2048-768))
            opaque = tile.getchannel('A').point(lambda a: 255 if a >= 115 else 0)
            coverage = opaque.histogram()[255] / (128*128)
            assert .40 < coverage < .65, f'{name} lost its cutout'
            red, green, blue, _ = ImageStat.Stat(tile, opaque).mean
            assert red > green and (green > blue if i < 2 else blue > green), name
            print(f'{name} visible petal coverage {coverage:.1%}')


if __name__ == '__main__':
    main()
