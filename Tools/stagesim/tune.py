from stages import *
import sys
def count(name, need):
    st=STAGES[name]; c=0; ex=[]
    xs=[x*0.5 for x in range(-8,9)]; ys=[y*0.5 for y in range(-15,15)]
    for sign in st['allowed']:
      for x in xs:
        for y in ys:
          for S in (6,10,14,18,24,30):
            src=st['preset']+[(x,y,sign,S,5.0)]
            n=sum(run(d,src,st['polys'],st['goal'])=='GOAL' for d in drops(st))
            if n>=need: c+=1; ex.append((n,sign,x,y,S))
    ex.sort(reverse=True); return c, ex[:6]
