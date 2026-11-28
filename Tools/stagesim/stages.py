from sim import *
import sys
# Must match Assets/GRAVITO/Scripts/Core/StageLibrary.cs
STAGES={
 'Stage01': dict(drop=(-3.8,-1.8), dropy=7.4, goal=(2.2,-7.0),
   polys=[box(-2.5,-1.0,4.0,0.45)], preset=[], allowed=[1], max=1),
 'Stage02': dict(drop=(-1.0,1.0), dropy=7.4, goal=(2.6,-7.0),
   polys=[box(1.75,1.0,5.5,0.45), box(-2.25,-3.5,4.5,0.45)], preset=[], allowed=[1], max=2),
 'Stage03': dict(drop=(-1.0,1.0), dropy=7.4, goal=(0.0,-7.0),
   polys=[regular(-2.4,-4.6,6,0.85,30), regular(2.4,-4.6,6,0.85,30), box(0,-1.0,3.2,0.4)],
   preset=[(0.0,-3.2,-1,14,4.5)], allowed=[1,-1], max=2),
}
def drops(st):
    a,b=st['drop']; return [(a+0.25+(b-a-0.5)*i/4, st['dropy']) for i in range(5)]

def nosource(name):
    st=STAGES[name]; return [run(d, st['preset'], st['polys'], st['goal']) for d in drops(st)]

def search1(name, strengths=(6,10,14,18,24,30)):
    st=STAGES[name]; sols=[]
    xs=[x*0.5 for x in range(-8,9)]; ys=[y*0.5 for y in range(-15,15)]
    for sign in st['allowed']:
      for x in xs:
        for y in ys:
          for S in strengths:
            src=st['preset']+[(x,y,sign,S,5.0)]
            res=[run(d,src,st['polys'],st['goal']) for d in drops(st)]
            n=res.count('GOAL')
            if n>=3: sols.append((n,sign,x,y,S))
    return sols
if __name__=='__main__':
    for n in STAGES: print(n,'no player source:',nosource(n))
