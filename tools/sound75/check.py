from measure import *
for q in plan:
    path=root/'raw'/(q['name']+'.wav')
    if not path.exists() or not q['c']:continue
    x=read(path)
    b=steady(x,q)
    print(q['name'], 'reject' if not b else [round(b[2]*120/q['c']),round(b[3],2),b[4]])
