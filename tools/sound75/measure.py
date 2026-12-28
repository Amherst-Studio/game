import json, subprocess as sp, wave, re
from pathlib import Path
import numpy as np

root = Path('../_builds/sound75')
rate = 48000
plan=[]
for line in (root/'TAKES.md').read_text().splitlines()[2:]:
    if not line.startswith('|'):break
    _,name,prompt,duration,loop,*_=line.split('|')
    c=dict(flat=8,four=4,six=6,eight=8,rally=4,old=4,pickup=6,diesel=6,tractor=4,twin=2,single=1,hybrid=4).get(name.split('_')[0],0)
    rpm=int(re.search(r'(\d+) RPM',prompt)[1]) if c else 0
    plan.append(dict(name=name,prompt=prompt,seconds=float(duration),loop=loop=='true',c=c,rpm=rpm))

def read(path):
    with wave.open(str(path)) as f:
        assert f.getframerate()==rate and f.getsampwidth()==2
        return np.frombuffer(f.readframes(f.getnframes()),'<i2').reshape(-1,f.getnchannels()).mean(axis=1)/32768

def track(x,q):
    # Use the strongest supported order of a harmonic comb.
    y=x[:len(x)//8*8].reshape(-1,8).mean(axis=1)
    frames=np.lib.stride_tricks.sliding_window_view(y,4800)[600::1200]
    spectra=abs(np.fft.rfft(frames*np.hanning(4800),24000))[:,:6000]
    avg=np.median(spectra,axis=0)
    target=q['rpm']*q['c']/120
    fs=np.arange(max(10,int(target*.57)),target*1.58,.25)
    orders=np.arange(1,9)
    bins=np.rint(fs[:,None]*orders*4).astype(int).clip(0,len(avg)-1)
    scores=np.sum(np.log1p(avg[bins]/max(.01,np.median(avg)*12))/np.sqrt(orders),axis=1)*np.exp(-.5*(np.log(fs/target)/.46)**2)
    f=fs[scores.argmax()]
    peaks=[]
    for h in orders:
        k=round(f*h*4)
        if k>=len(avg) or avg[k]<max(np.median(avg)*15,avg.max()*.045):continue
        w=max(8,round(.085*k))
        a=spectra[:,k-w:k+w+1]
        j=a.argmax(axis=1)+k-w
        v=np.arange(len(j))
        l,m,r=[np.log(spectra[v,j+i]+1e-8) for i in [-1,0,1]]
        hz=(j+.5*(l-r)/(l-2*m+r-1e-12))/(4*h)
        peaks.append((avg[k],hz,h))
    if not peaks:return 0,100,0
    _,hz,h=max(peaks,key=lambda z:z[0])
    return np.median(hz),np.ptp(hz)*100/np.median(hz),h
if __name__=='__main__':
    for q in plan:
        path=root/'raw'/(q['name']+'.wav')
        if not path.exists() or not q['c']:continue
        x=read(path)
        f,d,h=track(x,q)
        print(q['name'],round(f,2),round(f*120/q['c']),round(d,2),h,round(abs(x).max(),3))

def steady(x,q):
    best=None
    for start in range(0,len(x)-76800+1,12000):
        y=x[start:start+76800]
        f,d,h=track(y,q)
        if not f or d>3: continue
        rms=np.sqrt(np.mean(y.reshape(-1,4800)**2,axis=1))
        if rms.max()>rms.min()*2.2:continue
        score=d+2*abs(np.log(f*120/q['c']/q['rpm']))+np.std(rms)/rms.mean()
        if best is None or score<best[0]:best=(score,start,f,d,h)
    return best
