using System;using System.Diagnostics;
class B{static float SS(float a,float b,float x){float t=Math.Max(0,Math.Min(1,(x-a)/(b-a)));return t*t*(3-2*t);}
static float[] L=new float[1026];static float H(float d2,float amp,float inv,float cut){float f=d2/cut*1024;int i=(int)f;if(i>=1024)return 0;float t=f-i;return amp*(L[i]+(L[i+1]-L[i])*t);}
static void Main(){for(int i=0;i<=1024;i++){float u=i/1024f;L[i]=(float)Math.Pow(1+u*49,-0.9)*(1-SS(0.36f,1,u));}int nx=109,ny=185,n=nx*ny;float ox=-13.5f,oy=-12f,c=0.25f;float[] a=new float[n],b=new float[n];
var rnd=new Random(1);int T=26;float[] tx=new float[T],ty=new float[T],amp=new float[T],inv=new float[T],cut=new float[T];
for(int k=0;k<T;k++){tx[k]=(float)(rnd.NextDouble()*9-4.5);ty[k]=(float)(rnd.NextDouble()*16-8);bool src=k<6;float s=src?1.1f*1.2f:0.32f;amp[k]=src?(k%2==0?-1.6f:1.6f):-0.12f;inv[k]=1/(s*s);float cc=src?s*7:s*5;cut[k]=cc*cc;}
// naive
for(int i=0;i<n;i++){float px=ox+(i%nx)*c,py=oy+(i/nx)*c,h=0;for(int k=0;k<T;k++){float dx=px-tx[k],dy=py-ty[k];h+=H(dx*dx+dy*dy,amp[k],inv[k],cut[k]);}a[i]=h;}
var sw=Stopwatch.StartNew();int F=200;
for(int f=0;f<F;f++){Array.Clear(b,0,n);for(int k=0;k<T;k++){float r=(float)Math.Sqrt(cut[k]);int x0=Math.Max(0,(int)Math.Floor((tx[k]-r-ox)/c)),x1=Math.Min(nx-1,(int)Math.Ceiling((tx[k]+r-ox)/c)),y0=Math.Max(0,(int)Math.Floor((ty[k]-r-oy)/c)),y1=Math.Min(ny-1,(int)Math.Ceiling((ty[k]+r-oy)/c));
for(int y=y0;y<=y1;y++){float dy=oy+y*c-ty[k];for(int x=x0;x<=x1;x++){float dx=ox+x*c-tx[k];float d2=dx*dx+dy*dy;if(d2<cut[k])b[y*nx+x]+=H(d2,amp[k],inv[k],cut[k]);}}}}
double ms=sw.Elapsed.TotalMilliseconds/F;float md=0;for(int i=0;i<n;i++)md=Math.Max(md,Math.Abs(a[i]-b[i]));
Console.WriteLine("windowed: "+ms.ToString("0.000")+" ms/frame, max |naive-windowed| = "+md);}}
