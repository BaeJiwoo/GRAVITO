"""Python port of GRAVITO ball physics (GravityMath/GravityManager/BallController defaults).
Used to sanity-check stage solvability outside Unity. Obstacle contact = stop (conservative:
the real game bounces, which can only add solutions)."""
import math, itertools

G=(0.0,-2.5); SOFT=0.6; FALL=2.0; MAXA=40.0; MAXV=14.0; DT=0.02; V0=(0.0,-0.5); R=0.22

def smooth(e0,e1,x):
    t=min(1,max(0,(x-e0)/(e1-e0))); return t*t*(3-2*t)

def accel(p, sources):
    ax,ay=G
    for (sx,sy,sign,S,rng) in sources:
        dx=sx-p[0]; dy=sy-p[1]; r2=dx*dx+dy*dy
        if r2>=rng*rng or r2<1e-10: continue
        r=math.sqrt(r2); mag=S/max((r2+SOFT*SOFT)**(FALL/2),1e-6)
        f=1-smooth(0.75,1,r/rng); s=sign*mag*f/r
        ax+=dx*s; ay+=dy*s
    m=math.hypot(ax,ay)
    if m>MAXA: ax*=MAXA/m; ay*=MAXA/m
    return ax,ay

def seg_dist(p,a,b):
    abx=b[0]-a[0]; aby=b[1]-a[1]; t=((p[0]-a[0])*abx+(p[1]-a[1])*aby)/(abx*abx+aby*aby)
    t=min(1,max(0,t)); cx=a[0]+abx*t; cy=a[1]+aby*t; return math.hypot(p[0]-cx,p[1]-cy)

def inside(p,poly):
    c=False; n=len(poly)
    for i in range(n):
        a=poly[i]; b=poly[(i+1)%n]
        if (a[1]>p[1])!=(b[1]>p[1]) and p[0]<(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0]: c=not c
    return c

def hits(p,polys):
    for poly in polys:
        if inside(p,poly): return True
        for i in range(len(poly)):
            if seg_dist(p,poly[i],poly[(i+1)%len(poly)])<R: return True
    return False

def box(cx,cy,w,t,rot=0):
    hw,ht=w/2,t/2; c,s=math.cos(math.radians(rot)),math.sin(math.radians(rot))
    return [(cx+x*c-y*s, cy+x*s+y*c) for x,y in [(-hw,-ht),(hw,-ht),(hw,ht),(-hw,ht)]]

def regular(cx,cy,n,r,rot=0):
    return [(cx+r*math.cos(2*math.pi*i/n+math.radians(rot)), cy+r*math.sin(2*math.pi*i/n+math.radians(rot))) for i in range(n)]

def run(start, sources, polys, goal, goal_r=0.8, bounds=(-4.5,-8,4.5,8), margin=3, steps=1500):
    p=list(start); v=list(V0)
    for i in range(steps):
        a=accel(p,sources)
        v[0]+=a[0]*DT; v[1]+=a[1]*DT
        m=math.hypot(*v)
        if m>MAXV: v[0]*=MAXV/m; v[1]*=MAXV/m
        p[0]+=v[0]*DT; p[1]+=v[1]*DT
        if math.hypot(p[0]-goal[0],p[1]-goal[1])<=goal_r+R: return 'GOAL'
        if hits(p,polys): return 'HIT'
        if not(bounds[0]-margin<p[0]<bounds[2]+margin and bounds[1]-margin<p[1]<bounds[3]+margin): return 'OUT'
    return 'TIME'

def closest_on_poly(p, poly):
    best=None
    for i in range(len(poly)):
        a=poly[i]; b=poly[(i+1)%len(poly)]
        abx=b[0]-a[0]; aby=b[1]-a[1]; t=((p[0]-a[0])*abx+(p[1]-a[1])*aby)/(abx*abx+aby*aby)
        t=min(1,max(0,t)); c=(a[0]+abx*t, a[1]+aby*t); d=math.hypot(p[0]-c[0],p[1]-c[1])
        if best is None or d<best[0]: best=(d,c)
    return best

def run_bounce(start, sources, polys, goal, goal_r=0.8, bounds=(-4.5,-8,4.5,8), margin=3, steps=1500, e=0.45):
    """Like run(), but balls bounce off obstacles (closer to the Unity result)."""
    p=list(start); v=list(V0)
    for i in range(steps):
        a=accel(p,sources)
        v[0]+=a[0]*DT; v[1]+=a[1]*DT
        m=math.hypot(*v)
        if m>MAXV: v[0]*=MAXV/m; v[1]*=MAXV/m
        p[0]+=v[0]*DT; p[1]+=v[1]*DT
        for poly in polys:
            d,c=closest_on_poly(p,poly); ins=inside(p,poly)
            if ins or d<R:
                nx,ny=(p[0]-c[0],p[1]-c[1])
                if d<1e-6: continue
                nx/=d; ny/=d
                if ins: nx,ny=-nx,-ny
                p[0]=c[0]+nx*R; p[1]=c[1]+ny*R
                vn=v[0]*nx+v[1]*ny
                if vn<0: v[0]-=(1+e)*vn*nx; v[1]-=(1+e)*vn*ny
        if math.hypot(p[0]-goal[0],p[1]-goal[1])<=goal_r+R: return 'GOAL'
        if not(bounds[0]-margin<p[0]<bounds[2]+margin and bounds[1]-margin<p[1]<bounds[3]+margin): return 'OUT'
    return 'TIME'
