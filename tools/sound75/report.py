from pack import *
def level(x):
    return round(10*np.log10(sum(10**(loud(a)/10) for a in x.T)),1)
def sample(p):
    with wave.open(str(p)) as w:
        return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,2)/32768
table=['|Scene|Idle LUFS|Pull LUFS|Pass 400 ms LUFS|Peak dB|Max step|Isolated spikes|','|---|---:|---:|---:|---:|---:|---:|']
for folder in ['before','after']:
 for p in sorted((root/folder).glob('*.wav')):
    if p.stem=='compare':continue
    x=sample(p)
    full=len(x)==25*rate
    diff=np.abs(np.diff(x,axis=0))
    clicks=np.sum((diff[1:]>.12)&(diff[1:]>8*(diff[:-1]+.001))&(diff[1:]>8*(np.roll(diff,-1,axis=0)[1:]+.001)))
    a=level(x[rate:4*rate]) if full else '-'
    b=level(x[13*rate:16*rate]) if full else '-'
    c=level(x[int(2.8*rate):int(3.2*rate)]) if not full else '-'
    table.append(f'|{folder}/{p.stem}|{a}|{b}|{c}|{db(abs(x).max()):.2f}|{diff.max():.4f}|{clicks}|')
    if 'coupe' in p.name:print(table[-1],flush=True)
with wave.open(str(root/'after/compare.wav'),'wb') as f:
 f.setparams((2,2,rate,0,'NONE','NONE'))
 for i,j in [(0,4),(4,10),(10,16),(16,25)]:
    for folder in ['before','after']:
        x=sample(root/folder/'coupe-outside.wav')[i*rate:j*rate].copy()
        ramp=np.linspace(0,1,960)[:,None]
        x[:960]*=ramp;x[-960:]*=ramp[::-1]
        f.writeframes((x*32768).astype('<i2').tobytes())
(root/'after/report.md').write_text('Stereo K weighted window means. Idle 1-4 s, pull 13-16 s, pass or crash 2.8-3.2 s. Isolated spikes count steps over 0.12 FS and 8 times both adjacent steps. See ../measure.md for OGG seams and firing drift.\n\n'+'\n'.join(table)+'\n')
