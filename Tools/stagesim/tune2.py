from stages import *
STAGES['Stage01'].update(polys=[box(-2.5,-1.0,4.0,0.45)], goal=(2.2,-7.0))
STAGES['Stage02'].update(drop=(-1.0,1.0), goal=(2.6,-7.0), polys=[box(1.75,1.0,5.5,0.45), box(-2.25,-3.5,4.5,0.45)])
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
