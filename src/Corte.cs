using System; using System.Collections.Generic; using System.Drawing; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Threading.Tasks;
namespace Violeta {
public struct Pt { public double X,Y; public Pt(double x,double y){X=x;Y=y;} public static Pt operator+(Pt a,Pt b){return new Pt(a.X+b.X,a.Y+b.Y);} public static Pt operator-(Pt a,Pt b){return new Pt(a.X-b.X,a.Y-b.Y);} public static Pt operator*(Pt a,double k){return new Pt(a.X*k,a.Y*k);} public double Por(Pt b){return X*b.X+Y*b.Y;} public double Largo{get{return Math.Sqrt(X*X+Y*Y);}} public Pt Unidad(){ double l=Largo; return l<1e-12?new Pt(0,0):this*(1/l); } }
/// Un trazo cerrado: punto inicial y curvas Bezier (control 1, control 2, final).
public class Trazo { public Pt Inicio; public List<Pt[]> Curvas=new List<Pt[]>(); }
/// Linea de corte alrededor de un dibujo. Medidas en mm desde la esquina de arriba a la izquierda de la imagen, con Y hacia abajo.
public class Contorno {
  public List<Trazo> Trazos=new List<Trazo>(); public int Piezas,Huecos,ManchasAfuera; public double AnchoMm,AltoMm,MinX,MinY,MaxX,MaxY; public bool TodaLaFoto;
  public int Nodos{get{return Trazos.Sum(t=>t.Curvas.Count);}}
  /// Usa la imagen sin semitonos: los puntitos no se cortan.
  public static Contorno De(Img orig,Ajustes a){ if(!a.Corte) return null; var b=a.Copia(); b.Modo=ModoTrama.Nada; return Calcular(Proceso.Aplicar(orig,b),a.CorteSep,a.CorteUnir,a.CorteMancha,a.CorteHuecos); }
  public static Contorno Calcular(Img m,double sep,double unir,double mancha,bool huecos){
    var r=new Contorno{AnchoMm=m.W/m.Dpi*25.4,AltoMm=m.H/m.Dpi*25.4}; double px=25.4/m.Dpi, pad=Math.Max(sep,0)+unir+1.5, paso=Math.Max(.08,(Math.Max(r.AnchoMm,r.AltoMm)+2*pad)/2400);
    int W=(int)Math.Ceiling((r.AnchoMm+2*pad)/paso)+2,H=(int)Math.Ceiling((r.AltoMm+2*pad)/paso)+2; var dib=new bool[W*H];
    Parallel.For(0,H,y=>{ double v=(y*paso-pad)/px-.5; if(v<-1||v>m.H)return; for(int x=0;x<W;x++){ double u=(x*paso-pad)/px-.5; if(u<-1||u>m.W)continue; int i=(int)Math.Floor(u),j=(int)Math.Floor(v); double fx=u-i,fy=v-j; dib[y*W+x]=Al(m,i,j)*(1-fx)*(1-fy)+Al(m,i+1,j)*fx*(1-fy)+Al(m,i,j+1)*(1-fx)*fy+Al(m,i+1,j+1)*fx*fy>=100; } });
    var sueltas=Manchas(dib,W,H,Math.PI/4*mancha*mancha/(paso*paso)); if(!dib.Any(b=>b)) return r;
    float s=(float)(sep/paso),n=(float)(unir/paso); var f=Firmada(dib,W,H); if(n>0){ var d2=new bool[W*H]; for(int i=0;i<f.Length;i++) d2[i]=f[i]<=s+n; f=Firmada(d2,W,H); for(int i=0;i<f.Length;i++) f[i]+=n; } else for(int i=0;i<f.Length;i++) f[i]-=s;
    Suavizar(f,W,H,(int)Math.Round(Math.Max(.18,Math.Min(.5,px*.7))/paso));
    for(int x=0;x<W;x++){ f[x]=Math.Max(f[x],1); f[(H-1)*W+x]=Math.Max(f[(H-1)*W+x],1); } for(int y=0;y<H;y++){ f[y*W]=Math.Max(f[y*W],1); f[y*W+W-1]=Math.Max(f[y*W+W-1],1); }
    if(!huecos) Tapar(f,W,H); r.ManchasAfuera=sueltas.Count(i=>f[i]>0);
    foreach(var l in Lazos(f,W,H)){ double ar=0; for(int i=0;i<l.Count;i++){ var p=l[i]; var q=l[(i+1)%l.Count]; ar+=p.X*q.Y-q.X*p.Y; } ar*=.5*paso*paso; if(Math.Abs(ar)<(ar<0?2:.8)) continue; // menos que eso no se puede pelar
      var t=Ajustar(l.Select(p=>new Pt(p.X*paso-pad,p.Y*paso-pad)).ToList(),paso); if(t==null)continue; r.Trazos.Add(t); if(ar>0)r.Piezas++; else r.Huecos++; }
    var ps=r.Puntos().SelectMany(z=>z).ToList(); if(ps.Count>0){ r.MinX=ps.Min(p=>p.X); r.MaxX=ps.Max(p=>p.X); r.MinY=ps.Min(p=>p.Y); r.MaxY=ps.Max(p=>p.Y); } r.TodaLaFoto=Proceso.PorcentajeTransparente(m)<.3; return r; }
  static int Al(Img m,int x,int y){ return x<0||y<0||x>=m.W||y>=m.H?0:(int)((uint)m.P[y*m.W+x]>>24); }
  /// Borra las manchas chicas y devuelve una celda de cada una.
  static List<int> Manchas(bool[] d,int W,int H,double min){ var fuera=new List<int>(); if(min<=1) return fuera; var visto=new bool[d.Length]; var pila=new Stack<int>(); var isla=new List<int>(); for(int k=0;k<d.Length;k++){ if(!d[k]||visto[k])continue; isla.Clear(); long n=0; pila.Push(k); visto[k]=true;
      while(pila.Count>0){ int i=pila.Pop(); n++; if(n<=min+1)isla.Add(i); int x=i%W,y=i/W; for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++){ int xx=x+a,yy=y+b; if(xx<0||yy<0||xx>=W||yy>=H)continue; int j=yy*W+xx; if(d[j]&&!visto[j]){visto[j]=true;pila.Push(j);} } } if(n<min){ foreach(int i in isla)d[i]=false; fuera.Add(k); } } return fuera; }
  /// Distancia al borde del dibujo: positiva afuera, negativa adentro (en celdas).
  static float[] Firmada(bool[] d,int W,int H){ var a=Distancia(d,W,H,true); var b=Distancia(d,W,H,false); Parallel.For(0,a.Length,i=>{ a[i]=d[i]?.5f-(float)Math.Sqrt(b[i]):(float)Math.Sqrt(a[i])-.5f; }); return a; }
  // Transformada de distancia exacta (Felzenszwalb y Huttenlocher).
  static float[] Distancia(bool[] d,int W,int H,bool a){ var r=new float[W*H]; for(int i=0;i<r.Length;i++) r[i]=d[i]==a?0:1e10f; Parallel.For(0,W,x=>{ var c=new float[H]; for(int y=0;y<H;y++)c[y]=r[y*W+x]; Una(c); for(int y=0;y<H;y++)r[y*W+x]=c[y]; }); Parallel.For(0,H,y=>{ var c=new float[W]; Array.Copy(r,y*W,c,0,W); Una(c); Array.Copy(c,0,r,y*W,W); }); return r; }
  static void Una(float[] f){ int n=f.Length,k=0; var g=(float[])f.Clone(); var v=new int[n]; var z=new double[n+1]; z[0]=-1e20; z[1]=1e20; for(int q=1;q<n;q++){ double s; while(true){ int p=v[k]; s=((g[q]+(double)q*q)-(g[p]+(double)p*p))/(2.0*(q-p)); if(s<=z[k]&&k>0)k--; else break; } if(s<=z[k]){ v[0]=q; z[0]=-1e20; z[1]=1e20; k=0; continue; } k++; v[k]=q; z[k]=s; z[k+1]=1e20; } k=0; for(int q=0;q<n;q++){ while(z[k+1]<q)k++; f[q]=(float)Math.Min(1e10,(double)(q-v[k])*(q-v[k])+g[v[k]]); } }
  static void Suavizar(float[] f,int W,int H,int r){ if(r<1)return; for(int k=0;k<2;k++){ Parallel.For(0,H,y=>{ var c=new float[W]; Array.Copy(f,y*W,c,0,W); Caja(c,r); Array.Copy(c,0,f,y*W,W); }); Parallel.For(0,W,x=>{ var c=new float[H]; for(int y=0;y<H;y++)c[y]=f[y*W+x]; Caja(c,r); for(int y=0;y<H;y++)f[y*W+x]=c[y]; }); } }
  static void Caja(float[] c,int r){ int n=c.Length; var g=(float[])c.Clone(); double s=0; Func<int,float> e=i=>g[i<0?0:i>=n?n-1:i]; for(int i=-r;i<=r;i++)s+=e(i); for(int i=0;i<n;i++){ c[i]=(float)(s/(2*r+1)); s+=e(i+r+1)-e(i-r); } }
  /// Rellena los huecos: todo lo que no se alcanza desde afuera pasa a ser parte de la pieza.
  static void Tapar(float[] f,int W,int H){ var v=new bool[f.Length]; var p=new Stack<int>(); p.Push(0); v[0]=true; while(p.Count>0){ int i=p.Pop(),x=i%W,y=i/W; if(x>0)Ir(f,v,p,i-1); if(x<W-1)Ir(f,v,p,i+1); if(y>0)Ir(f,v,p,i-W); if(y<H-1)Ir(f,v,p,i+W); } for(int i=0;i<f.Length;i++) if(!v[i]&&f[i]>0) f[i]=-Math.Max(.01f,f[i]); }
  static void Ir(float[] f,bool[] v,Stack<int> p,int j){ if(!v[j]&&f[j]>0){v[j]=true;p.Push(j);} }
  /// Curvas de nivel cero. El interior queda siempre a la derecha: asi los huecos dan area negativa.
  static List<List<Pt>> Lazos(float[] f,int W,int H){ var sig=new Dictionary<int,int>(); for(int y=0;y<H-1;y++)for(int x=0;x<W-1;x++){ int i=y*W+x; float a=f[i],b=f[i+1],c=f[i+W+1],e=f[i+W]; int k=(a<=0?1:0)|(b<=0?2:0)|(c<=0?4:0)|(e<=0?8:0); if(k==0||k==15)continue; int T=2*i,L_=2*i+1,B=2*(i+W),R=2*(i+1)+1;
      switch(k){ case 1:sig[T]=L_;break; case 2:sig[R]=T;break; case 4:sig[B]=R;break; case 8:sig[L_]=B;break; case 3:sig[R]=L_;break; case 6:sig[B]=T;break; case 12:sig[L_]=R;break; case 9:sig[T]=B;break; case 14:sig[L_]=T;break; case 13:sig[T]=R;break; case 11:sig[R]=B;break; case 7:sig[B]=L_;break;
        case 5: if(a+b+c+e<=0){sig[T]=R;sig[B]=L_;}else{sig[T]=L_;sig[B]=R;} break; case 10: if(a+b+c+e<=0){sig[L_]=T;sig[R]=B;}else{sig[R]=T;sig[L_]=B;} break; } }
    var r=new List<List<Pt>>(); while(sig.Count>0){ int ini=sig.Keys.First(),k=ini; var l=new List<Pt>(); int n; while(sig.TryGetValue(k,out n)){ sig.Remove(k); int i=k/2,x=i%W,y=i/W; float a=f[i],b=(k&1)==0?f[i+1]:f[i+W]; double t=Math.Abs(b-a)<1e-9?.5:a/(double)(a-b); t=Math.Max(0,Math.Min(1,t)); l.Add((k&1)==0?new Pt(x+t,y):new Pt(x,y+t)); k=n; } if(l.Count>5) r.Add(l); } return r; }

  // ---- de puntos a curvas Bezier (Schneider, Graphics Gems) ----
  static Trazo Ajustar(List<Pt> p,double paso){ var q=new List<Pt>(); foreach(var a in p) if(q.Count==0||(a-q[q.Count-1]).Largo>paso*.35) q.Add(a); int n=q.Count; if(n<8) return null; int k=Math.Max(2,Math.Min(n/6,(int)Math.Round(.5/paso))); var ang=new double[n]; for(int i=0;i<n;i++) ang[i]=(q[i]-q[(i-k+n)%n]).Unidad().Por((q[(i+k)%n]-q[i]).Unidad());
    var esq=new List<int>(); for(int i=0;i<n;i++) if(ang[i]<.72){ bool m=true; for(int j=-k;j<=k&&m;j++){ double o=ang[(i+j+n)%n]; if(o<ang[i]||(o==ang[i]&&j<0))m=false; } if(m)esq.Add(i); }
    var cortes=esq.ToList(); if(cortes.Count<2){ int b=cortes.Count==1?cortes[0]:0; cortes=new List<int>{b,(b+n/3)%n,(b+2*n/3)%n}; } var t=new Trazo{Inicio=q[cortes[0]]}; Func<int,Pt> tan=i=>(q[(i+k)%n]-q[(i-k+n)%n]).Unidad();
    for(int c=0;c<cortes.Count;c++){ int a=cortes[c],b=cortes[(c+1)%cortes.Count]; var s=new List<Pt>(); for(int i=a;;i=(i+1)%n){ s.Add(q[i]); if(i==b&&s.Count>1)break; } int h=Math.Min(k,s.Count-1); var t1=esq.Contains(a)?(s[h]-s[0]).Unidad():tan(a); var t2=esq.Contains(b)?(s[s.Count-1-h]-s[s.Count-1]).Unidad():tan(b)*-1; Curva(s,0,s.Count-1,t1,t2,.05,t.Curvas,0); }
    var u=t.Curvas[t.Curvas.Count-1]; u[2]=t.Inicio; return t; }
  static void Curva(List<Pt> d,int a,int b,Pt t1,Pt t2,double tol,List<Pt[]> r,int prof){ if(b-a<2){ double l=(d[b]-d[a]).Largo/3; r.Add(new[]{d[a]+t1*l,d[b]+t2*l,d[b]}); return; }
    var u=new double[b-a+1]; for(int i=a+1;i<=b;i++)u[i-a]=u[i-a-1]+(d[i]-d[i-1]).Largo; for(int i=1;i<u.Length;i++)u[i]/=u[u.Length-1]; Pt[] c=null; int peor=(a+b)/2; for(int v=0;v<5;v++){ c=Generar(d,a,b,u,t1,t2); double e=0; for(int i=a+1;i<b;i++){ double x=(En(d[a],c,u[i-a])-d[i]).Largo; if(x>e){e=x;peor=i;} } if(e<tol){ r.Add(c); return; } if(e>tol*6)break; for(int i=a+1;i<b;i++)u[i-a]=Mejor(d[a],c,d[i],u[i-a]); }
    if(prof>40){ r.Add(c); return; } int h=Math.Min(3,Math.Min(peor-a,b-peor)); var tc=(d[peor-h]-d[peor+h]).Unidad(); Curva(d,a,peor,t1,tc,tol,r,prof+1); Curva(d,peor,b,tc*-1,t2,tol,r,prof+1); }
  static Pt[] Generar(List<Pt> d,int a,int b,double[] u,Pt t1,Pt t2){ double c00=0,c01=0,c11=0,x0=0,x1=0; for(int i=a;i<=b;i++){ double t=u[i-a],s=1-t,b0=s*s*s,b1=3*t*s*s,b2=3*t*t*s,b3=t*t*t; var A=t1*b1; var B=t2*b2; c00+=A.Por(A);c01+=A.Por(B);c11+=B.Por(B); var z=d[i]-(d[a]*(b0+b1)+d[b]*(b2+b3)); x0+=A.Por(z);x1+=B.Por(z); }
    double det=c00*c11-c01*c01,l=(d[b]-d[a]).Largo,al=Math.Abs(det)<1e-12?0:(x0*c11-x1*c01)/det,ar=Math.Abs(det)<1e-12?0:(c00*x1-c01*x0)/det; if(al<l*1e-3||ar<l*1e-3||al>l*4||ar>l*4) al=ar=l/3; return new[]{d[a]+t1*al,d[b]+t2*ar,d[b]}; }
  public static Pt En(Pt p,Pt[] c,double t){ double s=1-t; return p*(s*s*s)+c[0]*(3*t*s*s)+c[1]*(3*t*t*s)+c[2]*(t*t*t); }
  static double Mejor(Pt p,Pt[] c,Pt q,double t){ double s=1-t; var z=En(p,c,t)-q; var d1=((c[0]-p)*(s*s)+(c[1]-c[0])*(2*s*t)+(c[2]-c[1])*(t*t))*3; var d2=((c[1]-c[0]*2+p)*s+(c[2]-c[1]*2+c[0])*t)*6; double de=d1.Por(d1)+z.Por(d2); return Math.Abs(de)<1e-12?t:Math.Max(0,Math.Min(1,t-z.Por(d1)/de)); }
  /// Las curvas como puntos seguidos, para dibujar en pantalla.
  public List<List<Pt>> Puntos(){ return Trazos.Select(t=>{ var l=new List<Pt>{t.Inicio}; var p=t.Inicio; foreach(var c in t.Curvas){ int n=Math.Max(2,Math.Min(24,(int)((c[2]-p).Largo*2))); for(int i=1;i<=n;i++)l.Add(En(p,c,i/(double)n)); p=c[2]; } return l; }).ToList(); }
  /// Guarda el PNG y el SVG de corte con el mismo tamaño, para que coincidan al ponerlos uno sobre otro.
  public void Guardar(Img m,string png,string svg){ double px=25.4/m.Dpi; int iz=(int)Math.Ceiling(Math.Max(0,-MinX)/px),ar=(int)Math.Ceiling(Math.Max(0,-MinY)/px),de=(int)Math.Ceiling(Math.Max(0,MaxX-AnchoMm)/px),ab=(int)Math.Ceiling(Math.Max(0,MaxY-AltoMm)/px); var r=new Img(m.W+iz+de,m.H+ar+ab){Dpi=m.Dpi}; for(int y=0;y<m.H;y++) Array.Copy(m.P,y*m.W,r.P,(y+ar)*r.W+iz,m.W); r.GuardarPng(png);
    var c=CultureInfo.InvariantCulture; Func<Pt,string> f=p=>(p.X+iz*px).ToString("0.###",c)+" "+(p.Y+ar*px).ToString("0.###",c); string w=(r.W*px).ToString("0.###",c),h=(r.H*px).ToString("0.###",c); var s=new StringBuilder(); foreach(var t in Trazos){ s.Append("M"+f(t.Inicio)); foreach(var k in t.Curvas) s.Append("C"+f(k[0])+" "+f(k[1])+" "+f(k[2])); s.Append("Z"); }
    File.WriteAllText(svg,"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\""+w+"mm\" height=\""+h+"mm\" viewBox=\"0 0 "+w+" "+h+"\"><path d=\""+s+"\" fill=\"none\" stroke=\"#ff00ff\" stroke-width=\"0.1\"/></svg>\n",new UTF8Encoding(false)); }
}
}
