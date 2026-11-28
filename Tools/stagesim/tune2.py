from stages import *
def single(name, step=1.0, strengths=(8,14,20,26), signs=None):
    st=STAGES[name]; c=0; tot=0; ex=[]
    xs=[x*step for x in range(int(-4/step),int(4/step)+1)]; ys=[y*step for y in range(int(-7/step),int(7/step)+1)]
    for sign in (signs or st['allowed']):
      for x in xs:
        for y in ys:
          for S in strengths:
            tot+=1
            src=st['preset']+[(x,y,sign,S,5.0)]
            r=[run_bounce(d,src,st['polys'],st['goal'],steps=900) for d in drops(st)[::2]]
            if 'GOAL' in r: c+=1; ex.append((r.count('GOAL'),sign,x,y,S))
    ex.sort(reverse=True); return c,tot,ex[:5]
