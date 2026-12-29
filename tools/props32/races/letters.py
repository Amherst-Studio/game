"""python letters.py WORK. Rasterize the glyph table and permanent paint with the same Barlow paths."""
import csv, subprocess, sys
from pathlib import Path
work=Path(sys.argv[1]).resolve()
glyphs="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:.-$'"
with (work/'input'/'glyphs.csv').open('w',newline='') as f:
    rows=csv.writer(f)
    rows.writerow(['glyph','x','y'])
    for i,c in enumerate(glyphs):rows.writerow([c,(i%11)*93,(i//11)*124])
subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File',
                str(Path(__file__).with_name('print.ps1')),str(work)],check=True)
widths=(work/'widths.txt').read_text().split(',')
assert len(widths)==len(glyphs)
print(','.join(widths))