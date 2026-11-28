from stages import *
import random, time, sys
def pairs(name, n=2500, seed=1, signs=None):
    st=STAGES[name]; random.seed(seed); found=[]; t=time.time()
    ds=drops(st)[::2]
    for k in range(n):
        src=list(st['preset'])
        for j in range(2):
            sg=random.choice(signs or st['allowed'])
            src.append((round(random.uniform(-4,4),1), round(random.uniform(-7,7),1), sg, random.choice([8,12,16,20,26]), 5.0))
        res=[run(d,src,st['polys'],st['goal'],steps=900) for d in ds]
        if 'GOAL' in res: found.append((res.count('GOAL'),src[len(st['preset']):]))
        if time.time()-t>160: break
    return k+1, found
