# Own block lettering "grand / theft / amherst", drawn from rectangles on a grid. Nothing traced, no font.
import sys
from PIL import Image,ImageDraw,ImageFilter,ImageChops
U=26                      # pixels per grid unit (before scaling)
S=2.1; W=6.2; X=8.2       # stroke, width, x-height
A=3.0; D=2.6              # ascender, descender
def R(x0,y0,x1,y1): return (x0,y0,x1,y1)      # y up, 0 = baseline
G={
 'g':(W,[R(0,0,S,X),R(0,X-S,W,X),R(W-S,-D,W,X),R(0,0,W,1.7),R(0,-D,W,-D+1.6)]),
 'r':(5.3,[R(0,0,S,X),R(0,X-S,5.3,X),R(5.3-S,X-3.9,5.3,X)]),
 'a':(W,[R(0,X-1.9,W,X),R(W-S,0,W,X),R(0,0,W,1.8),R(0,3.3,W,5.0),R(0,0,S,5.0)]),
 'n':(W,[R(0,0,S,X),R(0,X-S,W,X),R(W-S,0,W,X)]),
 'd':(W,[R(0,0,S,X),R(0,X-S,W,X),R(0,0,W,S),R(W-S,0,W,X+A)]),
 't':(5.6,[R(1.1,0,1.1+S,X+1.9),R(0,X-1.9,5.6,X),R(1.1,0,5.6,S)]),
 'h':(W,[R(0,0,S,X+A),R(0,X-S,W,X),R(W-S,0,W,X)]),
 'e':(W,[R(0,0,S,X),R(0,X-1.9,W,X),R(W-S,3.3,W,X),R(0,3.3,W,4.9),R(0,0,W,1.8)]),
 'f':(5.2,[R(0,0,S,X+1.4),R(0,X+1.4-S,5.2,X+1.4),R(0,3.7,4.6,5.5)]),
 'm':(9.6,[R(0,0,S,X),R(0,X-S,9.6,X),R(3.75,0,3.75+S,X),R(9.6-S,0,9.6,X)]),
 's':(5.8,[R(0,X-1.9,5.8,X),R(0,3.3,S,X),R(0,3.3,5.8,4.9),R(5.8-S,0,5.8,4.9),R(0,0,5.8,1.8)]),
}
GAP=.75
def width(w): return sum(G[c][0] for c in w)+GAP*(len(w)-1)
L=[('grand',0,0),('theft',6.1,-12.1),('amherst',0,-24.2)]
def make(path,scale=1.0):
    M=8; w=max(x+width(t) for t,x,_ in L)+2*M; top=X+A+M; bottom=-24.2-M
    im=Image.new('L',(int(w*U),int((top-bottom)*U)),0); d=ImageDraw.Draw(im)
    for t,x,y in L:
        x+=M
        for c in t:
            gw,rs=G[c]
            for a,b,e,f in rs: d.rectangle([int((x+a)*U),int((top-(y+f))*U),int((x+e)*U)-1,int((top-(y+b))*U)-1],fill=255)
            x+=gw+GAP
    # softly rounded corners
    face=im.filter(ImageFilter.GaussianBlur(U*.32)).point(lambda v:255 if v>127 else 0)
    def grow(m,r):
        for _ in range(int(r*U/10)): m=m.filter(ImageFilter.MaxFilter(21))
        return m.filter(ImageFilter.GaussianBlur(U*.3)).point(lambda v:255 if v>127 else 0)
    def grown(m,r): # exact round growth in small steps
        for _ in range(int(round(r*U/7))): m=m.filter(ImageFilter.MaxFilter(15))
        return m
    def shrunk(m,r):
        for _ in range(int(round(r*U/7))): m=m.filter(ImageFilter.MinFilter(15))
        return m
    def solid(m):   # one closed shape: no slits, no holes
        m=shrunk(grown(m,3.4),2.4); f=m.copy(); ImageDraw.floodfill(f,(0,0),128); return f.point(lambda v:0 if v==128 else 255)
    soft=lambda m:m.filter(ImageFilter.GaussianBlur(U*.42)).point(lambda v:255 if v>127 else 0)
    edge=soft(solid(face)); line=soft(grown(edge,.27)); ring=ImageChops.subtract(line,edge)
    lit=face.filter(ImageFilter.GaussianBlur(U*.16)); bevel=ImageChops.subtract(face,face.filter(ImageFilter.MinFilter(9)))
    out=Image.new('RGBA',im.size,(0,0,0,0))
    out.paste((8,8,8,255),mask=line); out.paste((214,214,214,255),mask=ring); out.paste((255,255,255,255),mask=face); out.paste((196,196,196,255),mask=bevel)
    bb=out.getbbox(); out=out.crop(bb); h=int(1000*scale); out=out.resize((int(out.width*h/out.height),h),Image.LANCZOS); out.save(path); return out
if __name__=='__main__':
    print(make('logo.png').size)
