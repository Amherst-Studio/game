"""Blender 5.2 -P department.py -- <barlow800.ttf> <directory of dicks.py>"""
import bpy, sys, json
from pathlib import Path
font=bpy.data.fonts.load(sys.argv[-2])
words={}
for text in ['SHOES','TEAM SPORTS','CAMPING','FITNESS','BIKES','GUN COUNTER','CHECKOUT','$30','$25','$320','$150']:
    bpy.ops.object.text_add()
    ob=bpy.context.object
    ob.data.body=text
    ob.data.align_x='CENTER'
    ob.data.font=font
    ob.data.resolution_u=2
    ob.data.extrude=.012
    bpy.ops.object.convert(target='MESH')
    pts=[p.co[:] for p in ob.data.vertices]
    x0=min(x for x,y,z in pts)
    x1=max(x for x,y,z in pts)
    y0=min(y for x,y,z in pts)
    h=max(y for x,y,z in pts)-y0
    words[text]=[round((x1-x0)/h,6),[[round((x-(x1+x0)/2)/h,6),round((y-y0)/h,6),int(z>0)] for x,y,z in pts],
        [list(f.vertices) for f in ob.data.polygons if f.normal.z>-.5]]
    print(text,len(words[text][2]))
Path(sys.argv[-1],'departments.json').write_text(json.dumps(words,separators=(',',':')))
