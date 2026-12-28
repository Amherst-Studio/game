from measure import *
import sys

out=Path('Assets/StreamingAssets/Sound/cars')
out.mkdir(parents=True,exist_ok=True)
cache=root/'decoded'
cache.mkdir(exist_ok=True)
def db(x):return 20*np.log10(np.maximum(1e-10,x))
def rms(x):return np.sqrt(np.mean(x*x))
def loud(x):
    # BS.1770 K weighting at 48 kHz. Mean over the cut, without gating.
    z=np.exp(-2j*np.pi*np.fft.rfftfreq(len(x)))
    h=(1.53512486-2.69169619*z+1.19839281*z*z)/(1-1.69065929*z+.73248077*z*z)
    h*=(1-z)**2/(1-1.99004745*z+.99007225*z*z)
    return db(rms(np.fft.irfft(np.fft.rfft(x)*h,n=len(x))))-.691

def cut(x,q):
    if q['c']:
        b=steady(x,q)
        if b is None:raise ValueError('unstable or weak orders')
        _,start,f,d,h=b
        x=x[start:start+76800]
        # Align the first supported harmonic. Leave room for the tail overlap.
        phase=np.angle(np.dot(x*np.hanning(len(x)),np.exp(-2j*np.pi*h*f*np.arange(len(x))/rate)))
        offset=round(((-phase/(2*np.pi))%1)*rate/(f*h))
        fires=int((len(x)-offset-7200)*f/rate)
        n=round(fires*rate/f)
        x=x[offset:]
    else:
        d=h=fires=start=0
        n=min(len(x)-7200,round(rate*(6 if q['name']=='wail' else 1.55 if q['name'].startswith('horn') else 2.25)))
    if q['loop']:
        fade=min(7200,len(x)-n,n//3)
        a=np.linspace(0,np.pi/2,fade)
        y=x[:n].copy()
        y[:fade]=np.sin(a)*x[:fade]+np.cos(a)*x[n:n+fade]
    else:
        active=np.flatnonzero(abs(x)>abs(x).max()*.012)
        y=x[max(0,active[0]-800):active[-1]+2000].copy()
        k=min(len(y)//3,240)
        y[:k]*=np.linspace(0,1,k)
        y[-k:]*=np.linspace(1,0,k)
    return y,fires,d,int(h),start

def pack(q):
    name=q['name']
    x=read(root/'raw'/(name+'.wav'))
    peak=abs(x).max()
    floor=db(np.percentile(np.sqrt(np.mean(x[:len(x)//960*960].reshape(-1,960)**2,axis=1)),5))
    clips=np.sum(abs(x)>=.9999)
    whole=track(x,q)[1] if q['c'] else 0
    report=f'|{name}|{len(x)/rate:.3f}|{clips}|{db(peak):.1f}|{floor:.1f}|{loud(x):.1f}|{whole:.2f}|'
    try:
        if clips or peak<.003 or abs(len(x)/rate-q['seconds'])>.2:raise ValueError('level or duration')
        rejected={'light':'isolated chirp','burn':'mostly motor','startBike':'weak click','startBike_B':'two clicks','burn_B':'passing engine'}
        if name in rejected:raise ValueError(rejected[name])
        x-=x.mean()
        y,fires,d,h,start=cut(x,q)
        y*=min(.77/abs(y).max(),10**((-17-loud(y))/20))
        label=name.split('_')[0] if name in ('light_B','burn_C','startBike_C') else name
        path=out/(label+'.ogg')
        sp.run(['ffmpeg','-v','error','-y','-f','f32le','-ar','48000','-ac','1','-i','-','-c:a','libvorbis','-q:a','6',str(path)],input=y.astype('<f4').tobytes(),check=True)
        pcm=sp.check_output(['ffmpeg','-v','error','-i',str(path),'-f','s16le','-'])
        a=np.frombuffer(pcm,'<i2')/32768
        seam=abs(a[0]-a[-1])
        if abs(a).max()>.995 or seam>max(.04,np.percentile(abs(np.diff(a)),99.99)*1.2):
            path.unlink()
            raise ValueError('decoded peak or seam')
        (cache/(label+'.pcm')).write_bytes(pcm)
        hz=fires*rate/len(a)
        rpm=hz*120/q['c'] if fires else 0
        level=loud(a)
        rows.append(dict(name=label,take=name,cylinders=q['c'],rpm=round(rpm,4),fires=fires,loop=q['loop'],start=0,end=len(a),gain=round(10**(-level/20),6),lufs=round(level,3),source='ElevenLabs',prompt=q['prompt']))
        report+=f'{start/rate:.2f}|{h}|{hz:.3f}|{rpm:.1f}|{d:.2f}|{seam:.5f}|{level:.1f}|keep|'
    except ValueError as e:report+='-|-|-|-|-|-|-|reject '+str(e)+'|'
    return report
if __name__=='__main__':
    rows=[]
    logs=['|Name|s|Clips|Peak dB|5th pct dB|Mean LUFS|Raw drift %|Cut s|Order|Firing Hz|RPM|Cut drift %|Seam FS|OGG LUFS|Decision|','|'+'---|'*15]
    for q in plan:
        if not (root/'raw'/(q['name']+'.mp3')).exists():continue
        logs.append(pack(q))
        if 'reject' in logs[-1]:print(logs[-1],flush=True)
    for s in rows:
        if s['cylinders'] and s['rpm']<=0:raise ValueError(s['name'])
    assert len({s['name'] for s in rows})==len(rows)
    (root/'measure.md').write_text('\n'.join(logs)+'\n')
    (out/'cars.json').write_text(json.dumps({'sounds':rows},indent=2)+'\n')
    print(len(rows),sum(s['end']*2 for s in rows),sum(f.stat().st_size for f in out.glob('*.ogg')))
