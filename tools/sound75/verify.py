from measure import *
from collections import Counter

out=Path('Assets/StreamingAssets/Sound/cars')
sounds=json.loads((out/'cars.json').read_text())['sounds']
assert {s['name'] for s in sounds}=={p.stem for p in out.glob('*.ogg')}
assert len(sounds)==150 and len(plan)==166
assert all((root/'raw'/(s['name']+'.wav')).exists() for s in plan)
assert not list((root/'raw').glob('*.bad'))
total=sum(p.stat().st_size for p in out.glob('*') if p.suffix in ['.json','.ogg'])
assert total<15000000
kinds=Counter()
for s in sounds:
    name=s['name']
    assert (root/'decoded'/(name+'.pcm')).stat().st_size==2*s['end']
    assert s['source']=='ElevenLabs' and s['gain']>0 and s['start']==0
    if s['cylinders']:
        kinds[name.split('_')[0]]+=1
        assert abs(s['rpm']-120*48000*s['fires']/s['end']/s['cylinders'])<.001
assert len(kinds)==12 and all(n==(2 if k=='hybrid' else 5) for k,n in kinds.items())
for folder in ['before','after']:
    for name in 'coupe sedan van muscle rally box pickup bus tractor motorcycle scooter taxi'.split():
        for mode in ['outside','pass','cabin']:
            with wave.open(str(root/folder/(name+'-'+mode+'.wav'))) as f:
                assert f.getnchannels()==2 and f.getnframes()==48000*(6 if mode=='pass' else 25)
with wave.open(str(root/'after/compare.wav')) as f:assert f.getnframes()==50*48000
table=(root/'measure.md').read_text()
cuts=[l.split('|') for l in table.splitlines()[2:] if l.endswith('|keep|')]
assert len(cuts)==150 and all(float(c[12])<=3 and int(c[3])==0 for c in cuts)
print(kinds,total,max(float(c[12]) for c in cuts),max(float(c[13]) for c in cuts))
p=root/'TAKES.md'
body=p.read_text().split('\n## Results')[0].rstrip()
cost=sum(float(l.split('|')[5]) for l in body.splitlines()[2:])
p.write_text(body+f"""

## Results

The generation receipts total {cost:g} credits. The service changed its reported plan during generation. This is the sum of node costs, independent of changes to the account balance. There were 166 takes, 16 rejects and 150 selected files, totaling {total} bytes including the manifest. A suffix _B or _C marks a revised prompt for a rejected take.

The raw drift column describes the whole recording. Only the selected stationary section is looped. A value of 100 indicates insufficient harmonic evidence. The selected cut must stay within 3 percent peak-to-peak drift. RPM is estimated from the dominant supported harmonic order and the number of whole firings in the phase-matched loop. The noise floor is the fifth percentile of 20 ms RMS windows, which includes the engine itself. Seam is the absolute step between the first and last decoded samples. Loudness is ungated K-weighted mean. These measures cannot identify a vehicle, prove the absence of speech or music, or tell how convincing the blend sounds. I heard no clear speech or music in the selected previews.

The shipped files are 48 kHz mono Vorbis. The mixer stores filtered 24 kHz mono PCM and plays it on the 48 kHz clock. See after/report.md for the listening windows and clicks. Compare alternates old then new at 0-4, 4-10, 10-16 and 16-25 seconds of the ride.

"""+table)
