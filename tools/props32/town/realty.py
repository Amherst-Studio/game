"""Run shoptype.ps1 first. Blender -b --factory-startup -t 3 -P realty.py -- WORK"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from town import *
from farm import Farm,tilt,X,Y,Z
from market import patch
import farm

def atlas():
    rng=np.random.default_rng(9)
    letters=source('sale');grain=source('grain')
    base=np.full((512,1024,3),55,'u1')
    norm=np.zeros_like(base);norm[:]=[128,128,250]
    mask=np.zeros((512,1024,4),'u1');mask[:]=[0,245,0,68]
    def fill(key,x,y,w,h,c,t,gloss=68):
        farm.regions[key]=(2*x,4*y,2*w,4*h)
        r=np.s_[y:y+h,x:x+w]
        base[r]=np.clip(c,30,230)
        dy,dx=np.gradient(t)
        norm[r]=np.stack([128-88*dx,128-88*dy,dx*0+248],2).clip(0,255)
        mask[r]=[146 if key=='chain' else 0,245,0,gloss]
    y,x=np.indices((256,512))
    for key,u,v,c,ink in [('ForSale',0,256,[219,209,184],[115,44,39]),('Business',512,256,[36,73,69],[221,205,168]),('Sold',0,0,[137,46,39],[225,212,185])]:
        g=(grain[y%512,x%512]-.5)*26+rng.normal(0,2,x.shape)
        rim=np.minimum.reduce([x,511-x,y,255-y])
        a=np.maximum(letters[v:v+256,u:u+512],((rim>10)&(rim<17))|(rim==21))[:,:,None]
        color=(1-a)*c+a*ink+g[:,:,None]
        fill(key,u,v,512,256,color,g*.002,116)
    y,x=np.indices((128,512))
    t=(grain[y%512,x%512]-.5)*46+rng.normal(0,3,x.shape)
    t-=np.where((y<8)|(y>120),rng.uniform(1,29,x.shape),0)
    fill('white',512,128,512,128,[208,203,185]+t[:,:,None],t*.01,87)
    y,x=np.indices((128,320))
    t=rng.normal(0,22,x.shape)+9*np.sin(x*1.9)+6*np.sin(y*2.3)
    d=np.minimum(np.minimum(x,319-x),np.minimum(y,127-y)*1.62)
    t-=np.where((d<9)|((d>13)&(d<17)),62,0)
    fill('mat',512,0,320,128,[141,98,60]+t[:,:,None],t*.015,39)
    y,x=np.indices((128,192))
    t=rng.normal(0,6,x.shape)+18*np.sin(x*.192)
    fill('chain',832,0,192,128,[86,83,75]+t[:,:,None],t*.006,172)
    for s,a in [('Base',base),('Normal',norm),('Mask',mask)]:png(out/('Realty_'+s+'.png'),a)

def post(far):
    m=Farm(far)
    m.board((0,0,.873),(.111,.111,1.746),'white',ends=not far)
    m.board((.425,0,1.572),(1.144,.10,.094),'white')
    if not far:
        m.board((0,0,1.702),(.137,.137,.031),'white')
        m.board((.108,0,1.464),(.047,.083,.195),'white',tilt('Y',45))
        for z in (1.575,1.407):m.turned('chain',(0,-.056,z),[(0,.01),(.007,.008)],8,tilt('X',90))
    for x in [.348,.775]:
        if far:m.board((x,0,1.47),(.009,.012,.12),'chain',ends=False)
        else:
            for i in range(3):
                angle=math.radians(-29 if i%2 else 30)
                u=X*cos(angle)+Y*sin(angle)
                root=V((x,0,1.503-i*.037))
                m.pipe('chain',[root+u*(.013*cos(a))+Z*(.026*sin(a)) for a in np.linspace(0,tau,7)],.0041,3)
    return m

def board(far,key):
    m=Farm(far)
    if not far:m.board((.553,0,1.169),(.84,.035,.50),'white')
    for s in [-1,1]:
        m.faceplate(key,(.553,.018*s,1.169),.829,.491,s==1)
    return m

def mat(far):
    m=Farm(far)
    if not far:m.board((0,-.363,.008),(.9,.6,.016),'mat')
    patch(m,'mat',(-.448,-.661,.0164),(.448,-.661,.0164),(.448,-.065,.0164),(-.448,-.065,.0164))
    return m

if __name__=='__main__':
    atlas()
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    parts=[]
    for i in range(2):
        for key in ['Post','Mat','ForSale','Business','Sold']:
            m=post(i) if key=='Post' else mat(i) if key=='Mat' else board(i,key)
            parts.append(m.object('Realty_'+key+'_LOD'+str(i)))
    export('Realty',parts)
    for part in parts:bpy.context.collection.objects.unlink(part)
    for key in ['ForSale','Business','Sold']:
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
        objs=[]
        for p in parts:
            if p.name.split('_')[1] not in ('Post','Mat',key):continue
            o=p.copy();o.data=p.data.copy();o.name='View_'+p.name
            bpy.context.collection.objects.link(o);objs.append(o)
        render(key,objs)
