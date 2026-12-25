using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D;
using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Threading.Tasks; using System.IO;
namespace Violeta {
public enum ModoTrama { Nada=0, BordesDuros=1, SoloTransparencias=2, PrendaOscura=3, PrendaClara=4 }
public enum FormaPunto { Redondo=0, Elipse=1, Linea=2, Rombo=3 }
public class Ajustes {
  public bool FondoAuto; public int Tolerancia=40; public int ComerBorde=1;
  public List<Point> Clics=new List<Point>();
  public ModoTrama Modo=ModoTrama.Nada; public double Lpi=35, Angulo=22.5; public FormaPunto Forma=FormaPunto.Redondo;
  public bool Corte,CorteHuecos; public double CorteSep=1,CorteUnir=3,CorteMancha=2; // mm
  public Ajustes Copia(){ var a=(Ajustes)MemberwiseClone(); a.Clics=new List<Point>(Clics); return a; }
}
/// Imagen en memoria: un entero ARGB por pixel.
public class Img {
  public int W,H; public int[] P; public double Dpi=300;
  public Img(int w,int h){W=w;H=h;P=new int[w*h];}
  public static Img Abrir(string ruta){
    byte[] datos=File.ReadAllBytes(ruta);
    using(var ms=new MemoryStream(datos)) using(var b=new Bitmap(ms)){
      foreach(int id in b.PropertyIdList) if(id==0x0112){ int o=b.GetPropertyItem(id).Value[0];
        if(o==3)b.RotateFlip(RotateFlipType.Rotate180FlipNone); else if(o==6)b.RotateFlip(RotateFlipType.Rotate90FlipNone);
        else if(o==8)b.RotateFlip(RotateFlipType.Rotate270FlipNone); break; }
      double dpi=b.HorizontalResolution; var r=DesdeBitmap(b); r.Dpi=dpi>=30&&dpi<=2400?dpi:96; return r; }
  }
  public static Img DesdeBitmap(Bitmap b){
    if((long)b.Width*b.Height>120000000L) throw new AvisoException("La imagen es demasiado grande para procesarla entera. Achicala o partila en dos.");
    var r=new Img(b.Width,b.Height); 
    var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
    try{ for(int y=0;y<r.H;y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64()+(long)y*d.Stride),r.P,y*r.W,r.W);} finally{b.UnlockBits(d);}
    r.Dpi=b.HorizontalResolution; return r; }
  public Bitmap ABitmap(){
    var b=new Bitmap(W,H,PixelFormat.Format32bppArgb);
    var d=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
    try{ for(int y=0;y<H;y++) Marshal.Copy(P,y*W,new IntPtr(d.Scan0.ToInt64()+(long)y*d.Stride),W);} finally{b.UnlockBits(d);}
    b.SetResolution((float)Dpi,(float)Dpi); return b; }
  public void GuardarPng(string ruta){ using(var b=ABitmap()) b.Save(ruta,ImageFormat.Png); }
  public Img Clonar(){ var r=new Img(W,H); Array.Copy(P,r.P,P.Length); r.Dpi=Dpi; return r; }
  public Img Agrandar(double f){
    int nw=Math.Max(1,(int)Math.Round(W*f)), nh=Math.Max(1,(int)Math.Round(H*f));
    using(var src=ABitmap()) using(var dst=new Bitmap(nw,nh,PixelFormat.Format32bppArgb)){
      using(var g=Graphics.FromImage(dst)){ g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.CompositingMode=CompositingMode.SourceCopy;
        using(var ia=new ImageAttributes()){ ia.SetWrapMode(WrapMode.TileFlipXY);
          g.DrawImage(src,new Rectangle(0,0,nw,nh),0,0,W,H,GraphicsUnit.Pixel,ia);} }
      var r=DesdeBitmap(dst); r.Dpi=Dpi*f; return r; } }
}
public static class Proceso {
  static int Dist(int a,int b){ int r=Math.Abs(((a>>16)&255)-((b>>16)&255)),g=Math.Abs(((a>>8)&255)-((b>>8)&255)),z=Math.Abs((a&255)-(b&255)); return Math.Max(r,Math.Max(g,z)); }
  static int A(int c){return (int)((uint)c>>24);}
  /// Color que mas se repite en el borde de la imagen.
  public static int ColorDeFondo(Img m){
    var n=new Dictionary<int,int[]>(); 
    Action<int> v=i=>{ int c=m.P[i]; if(A(c)<10)return; int k=((c>>19)&31)<<10|((c>>11)&31)<<5|((c>>3)&31); int[] e; if(!n.TryGetValue(k,out e)){e=new int[4];n[k]=e;} e[0]++;e[1]+=(c>>16)&255;e[2]+=(c>>8)&255;e[3]+=c&255; };
    for(int x=0;x<m.W;x++){v(x);v((m.H-1)*m.W+x);} for(int y=0;y<m.H;y++){v(y*m.W);v(y*m.W+m.W-1);}
    int[] mejor=null; foreach(var e in n.Values) if(mejor==null||e[0]>mejor[0]) mejor=e;
    if(mejor==null) return 0; return unchecked((int)0xFF000000)|(mejor[1]/mejor[0])<<16|(mejor[2]/mejor[0])<<8|(mejor[3]/mejor[0]); }
  /// Relleno desde semillas: solo borra lo que esta CONECTADO, por eso no se come el negro de adentro.
  static void Regar(Img m,bool[] fuera,Stack<int> pila,int color,int tol){
    int W=m.W,H=m.H; var P=m.P;
    while(pila.Count>0){ int i=pila.Pop(); int y=i/W, x=i-y*W; if(fuera[i])continue; 
      int a=x; while(a>0&&!fuera[y*W+a-1]&&Igual(P[y*W+a-1],color,tol))a--;
      int b=x; while(b<W-1&&!fuera[y*W+b+1]&&Igual(P[y*W+b+1],color,tol))b++;
      for(int k=a;k<=b;k++)fuera[y*W+k]=true;
      for(int s=-1;s<=1;s+=2){ int yy=y+s; if(yy<0||yy>=H)continue; bool en=false;
        for(int k=a;k<=b;k++){ int j=yy*W+k; bool ok=!fuera[j]&&Igual(P[j],color,tol); if(ok&&!en){pila.Push(j);en=true;} else if(!ok)en=false; } } } }
  static bool Igual(int c,int color,int tol){ return A(c)<10||Dist(c,color)<=tol; }
  public static Img Aplicar(Img orig,Ajustes s){
    Img m=orig; bool[] fuera=null;
    if(s.FondoAuto||s.Clics.Count>0){
      fuera=new bool[m.P.Length]; int W=m.W,H=m.H;
      if(s.FondoAuto){ int c=ColorDeFondo(m); var p=new Stack<int>();
        // Solo arranca desde los tramos del borde que tocan una esquina: si el logo llega al borde de la foto, no se mete adentro.
        // Si queda un pedazo de fondo suelto, se ve en la vista previa y se borra tocandolo.
        Action<int,Func<int,int>> lado=(n,ix)=>{ int k; for(k=0;k<n&&Igual(m.P[ix(k)],c,s.Tolerancia);k++)p.Push(ix(k)); for(k=n-1;k>=0&&Igual(m.P[ix(k)],c,s.Tolerancia);k--)p.Push(ix(k)); };
        lado(W,k=>k); lado(W,k=>(H-1)*W+k); lado(H,k=>k*W); lado(H,k=>k*W+W-1);
        Regar(m,fuera,p,c,s.Tolerancia); }
      foreach(var q in s.Clics){ if(q.X<0||q.Y<0||q.X>=W||q.Y>=H)continue; int i=q.Y*W+q.X; if(fuera[i])continue;
        var p=new Stack<int>(); p.Push(i); Regar(m,fuera,p,m.P[i],s.Tolerancia); }
      for(int n=0;n<s.ComerBorde;n++){ var nu=new List<int>();
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){ int i=y*W+x; if(fuera[i])continue;
          if((x>0&&fuera[i-1])||(x<W-1&&fuera[i+1])||(y>0&&fuera[i-W])||(y<H-1&&fuera[i+W]))nu.Add(i);} 
        foreach(int i in nu)fuera[i]=true; }
      m=orig.Clonar(); for(int i=0;i<fuera.Length;i++) if(fuera[i]) m.P[i]=0; }
    if(s.Modo!=ModoTrama.Nada){ 
      // El punto se mide en lineas por pulgada IMPRESA. Antes de tramar, la imagen se lleva a una resolucion que depende
      // del lpi y no del archivo: asi el mismo lpi da el mismo punto venga de donde venga.
      double f=1,obj=Resolucion(s.Lpi); if(s.Modo!=ModoTrama.BordesDuros){ if(m.Dpi<obj-1) f=obj/m.Dpi; else if(m.Dpi>601) f=600/m.Dpi; }
      if(f>1&&(double)m.W*m.H*f*f>80e6) f=Math.Max(1,Math.Sqrt(80e6/((double)m.W*m.H)));
      if(f!=1) m=m.Agrandar(f); else if(m==orig) m=orig.Clonar();
      Tramar(m,s); }
    return m; }
  /// Al menos 10 pixeles por punto, entre 300 y 600 dpi.
  public static double Resolucion(double lpi){ return Math.Max(300,Math.Min(600,lpi*10)); }
  static double Umbral(double u,double v,FormaPunto f){ // u,v en [-.5,.5]; devuelve 0 (centro) a 1
    double a=Math.Cos(2*Math.PI*u), b=Math.Cos(2*Math.PI*v);
    switch(f){ case FormaPunto.Linea: return Math.Abs(v)*2; 
      case FormaPunto.Elipse: return .5-(a*.6+b*.4)*.5;
      case FormaPunto.Rombo: return Math.Abs(u)+Math.Abs(v);
      default: return .5-(a+b)*.25; } }
  /// Tabla para que un 30% de tono de un 30% de superficie, con cualquier forma de punto.
  static double[] Calibrar(FormaPunto f){ const int N=256; var l=new double[N*N];
    for(int y=0;y<N;y++)for(int x=0;x<N;x++) l[y*N+x]=Umbral((x+.5)/N-.5,(y+.5)/N-.5,f);
    Array.Sort(l); var t=new double[257]; for(int i=0;i<=256;i++) t[i]=l[Math.Min(N*N-1,(int)((long)i*N*N/256))]; return t; }
  static void Tramar(Img m,Ajustes s){
    int W=m.W; double paso=m.Dpi/Math.Max(5,s.Lpi), an=s.Angulo*Math.PI/180, cs=Math.Cos(an)/paso, sn=Math.Sin(an)/paso;
    var t=Calibrar(s.Forma);
    Parallel.For(0,m.H,y=>{ for(int x=0;x<W;x++){ int i=y*W+x,c=m.P[i]; int a=A(c); if(a==0){m.P[i]=0;continue;}
      int r=(c>>16)&255,g=(c>>8)&255,b=c&255; double cob=a/255.0;
      if(s.Modo==ModoTrama.BordesDuros){ m.P[i]=a>=128?c|unchecked((int)0xFF000000):0; continue; }
      if(s.Modo==ModoTrama.PrendaOscura){ int mx=Math.Max(r,Math.Max(g,b)); double k=mx/255.0; cob*=k; if(mx>0){r=(int)(r/k+.5);g=(int)(g/k+.5);b=(int)(b/k+.5);} }
      else if(s.Modo==ModoTrama.PrendaClara){ int mn=Math.Min(r,Math.Min(g,b)); double k=1-mn/255.0; cob*=k; if(k>0){r=(int)((r-mn)/k+.5);g=(int)((g-mn)/k+.5);b=(int)((b-mn)/k+.5);} }
      bool pinta; if(cob>=.97)pinta=true; else if(cob<=.04)pinta=false; else {
        double u=x*cs+y*sn, v=-x*sn+y*cs; u-=Math.Floor(u)+.5; v-=Math.Floor(v)+.5;
        pinta=Umbral(u,v,s.Forma)<t[(int)(cob*256)]; }
      m.P[i]=pinta?unchecked((int)0xFF000000)|Math.Min(255,r)<<16|Math.Min(255,g)<<8|Math.Min(255,b):0; } }); }
  public static double PorcentajeTransparente(Img m){ long n=0; for(int i=0;i<m.P.Length;i++) if(A(m.P[i])<10)n++; return 100.0*n/m.P.Length; }
}
}
