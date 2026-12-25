using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.IO.Compression;
using System.Text; using System.Text.RegularExpressions;
namespace Violeta {
public class InformePdf { public string Version="?", NormaX=""; public bool AdmiteTransparencia; public int Imagenes, ConMascara, ConRecuadroBlanco, NoLeidas; public double Mb;
  public bool Mal{get{return !AdmiteTransparencia||ConRecuadroBlanco>0;}} }
public static class RevisorPdf {
  /// avance(cuanto va de 0 a 1, imagen actual, total de imagenes)
  public static InformePdf Revisar(string ruta,Action<double,int,int> avance=null){ if(avance==null) avance=(x,y,z)=>{}; avance(0,0,0);
    var inf=new InformePdf(); byte[] d=File.ReadAllBytes(ruta); inf.Mb=d.Length/1048576.0;
    string t=Encoding.GetEncoding(28591).GetString(d);
    var mv=Regex.Match(t.Substring(0,Math.Min(1024,t.Length)),@"%PDF-(\d)\.(\d)"); if(!mv.Success) throw new AvisoException("Ese archivo no parece un PDF.");
    inf.Version=mv.Groups[1].Value+"."+mv.Groups[2].Value; int v=int.Parse(mv.Groups[1].Value)*10+int.Parse(mv.Groups[2].Value);
    int px=t.IndexOf("GTS_PDFXVersion",StringComparison.Ordinal);
    if(px>=0){ var mx=Regex.Match(t.Substring(px,Math.Min(80,t.Length-px)),@"PDF/X-\d+a?"); if(mx.Success) inf.NormaX=mx.Value; }
    inf.AdmiteTransparencia=v>=14&&!inf.NormaX.StartsWith("PDF/X-1")&&!inf.NormaX.StartsWith("PDF/X-3");
    int total=0,va=0; for(int q=0;(q=t.IndexOf("/Image",q,StringComparison.Ordinal))>=0;q+=6) if(q>8&&t.LastIndexOf("/Subtype",q,Math.Min(q,12),StringComparison.Ordinal)>=0&&!(q+6<t.Length&&char.IsLetter(t[q+6]))) total++;
    var masc=new HashSet<string>(); for(int q=0;(q=t.IndexOf("/SMask",q,StringComparison.Ordinal))>=0;q+=6){ var m=Regex.Match(t.Substring(q+6,Math.Min(24,t.Length-q-6)),@"^\s+(\d+)\s+\d+\s+R"); if(m.Success) masc.Add(m.Groups[1].Value); } avance(.15,0,total);
    int pos=0; while((pos=t.IndexOf("/Subtype",pos,StringComparison.Ordinal))>=0){ int p=pos+8; pos=p; while(p<t.Length&&(t[p]==' '||t[p]=='\r'||t[p]=='\n'))p++;
      if(string.CompareOrdinal(t,p,"/Image",0,6)!=0||(p+6<t.Length&&char.IsLetter(t[p+6])))continue; va++; avance(.15+.85*Math.Min(1,(va-1)/(double)Math.Max(1,total)),va,total);
      int ini=t.LastIndexOf(" obj",p,Math.Min(p,6000),StringComparison.Ordinal), fin=t.IndexOf("stream",p,StringComparison.Ordinal);
      if(ini<0||fin<0||fin-ini>12000)continue; string dic=t.Substring(ini,fin-ini); int dat=fin+6; if(dat<t.Length&&t[dat]=='\r')dat++; if(dat<t.Length&&t[dat]=='\n')dat++;
      int e=t.IndexOf("endstream",dat,StringComparison.Ordinal); if(e<0)e=d.Length; pos=e;
      var ml=Regex.Match(dic,@"/Length\s+(\d+)(?!\s+\d+\s+R)"); int largo=ml.Success?int.Parse(ml.Groups[1].Value):e-dat; if(dat+largo>d.Length)largo=e-dat;
      if(ml.Success&&dat+largo>e){ pos=dat+largo; }
      int w=Num(dic,"Width"),h=Num(dic,"Height"),bpc=Num(dic,"BitsPerComponent"); if(w<=0||h<=0)continue;
      if(dic.Contains("/ImageMask"))continue; 
      if(Regex.IsMatch(dic,@"/ColorSpace\s*/DeviceGray")&&EsMascara(t,ini,masc))continue;
      inf.Imagenes++; if(dic.Contains("/SMask")||Regex.IsMatch(dic,@"/Mask\b")){inf.ConMascara++;continue;}
      try{ bool? b=BordeBlanco(d,dat,largo,dic,w,h,bpc); if(b==null)inf.NoLeidas++; else if(b.Value)inf.ConRecuadroBlanco++; }catch{ inf.NoLeidas++; } }
    avance(1,total,total); return inf; }
  static bool EsMascara(string t,int ini,HashSet<string> masc){ int a=ini; while(a>0&&t[a-1]!='\n'&&t[a-1]!='\r'&&ini-a<30)a--; var m=Regex.Match(t.Substring(a,ini-a),@"(\d+)\s+\d+$"); return m.Success&&masc.Contains(m.Groups[1].Value); }
  static int Num(string s,string k){ var m=Regex.Match(s,"/"+k+@"\s+(\d+)"); return m.Success?int.Parse(m.Groups[1].Value):0; }
  /// true si las 4 esquinas y casi todo el borde de la imagen son blanco opaco.
  static bool? BordeBlanco(byte[] d,int ini,int largo,string dic,int w,int h,int bpc){
    Func<int,int,bool> blanco;
    if(dic.Contains("/DCTDecode")&&!dic.Contains("/FlateDecode")){ using(var ms=new MemoryStream(d,ini,largo)) using(var b=new Bitmap(ms)){ return Contar(b.Width,b.Height,(x,y)=>{ var c=b.GetPixel(x,y); return c.R>=250&&c.G>=250&&c.B>=250; }); } }
    if(!dic.Contains("/FlateDecode")||bpc!=8||Num(dic,"Predictor")>1) return null;
    byte[] r; using(var ms=new MemoryStream(d,ini+2,largo-2)) using(var z=new DeflateStream(ms,CompressionMode.Decompress)) using(var o=new MemoryStream()){ z.CopyTo(o); r=o.ToArray(); }
    int n=(int)(r.LongLength/((long)w*h)); if(n!=1&&n!=3&&n!=4) return null; if(n==1&&!dic.Contains("/DeviceGray")) return null;
    blanco=(x,y)=>{ long i=((long)y*w+x)*n; for(int k=0;k<n;k++) if(n==4?r[i+k]>5:r[i+k]<250) return false; return true; };
    return Contar(w,h,blanco); }
  static bool Contar(int w,int h,Func<int,int,bool> f){
    if(!(f(0,0)&&f(w-1,0)&&f(0,h-1)&&f(w-1,h-1))) return false; int si=0,t=0; 
    for(int x=0;x<w;x+=Math.Max(1,w/200)){t+=2;if(f(x,0))si++;if(f(x,h-1))si++;} for(int y=0;y<h;y+=Math.Max(1,h/200)){t+=2;if(f(0,y))si++;if(f(w-1,y))si++;} return si>t*.6; }
}
}
