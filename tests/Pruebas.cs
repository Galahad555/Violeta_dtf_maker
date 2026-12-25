using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.IO;using System.IO.Compression;using System.Linq;using System.Text;using System.Text.RegularExpressions;using System.Windows.Forms;using Violeta;
/// Archivos de prueba inventados: nada de clientes.
public static class Muestras {
  /// Logo con fondo negro, contorno verde y negro adentro que toca el borde izquierdo de la foto.
  public static Img Logo(){ using(var b=new Bitmap(900,600)) using(var g=Graphics.FromImage(b)) using(var f=new Font("Arial",92,FontStyle.Bold)){ g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(Color.Black);
    g.FillEllipse(Brushes.Lime,-60,60,900,480); g.FillEllipse(Brushes.Black,-30,90,840,420); g.FillEllipse(Brushes.White,300,110,190,150); g.FillEllipse(Brushes.Black,350,150,90,70);
    using(var d=new LinearGradientBrush(new Rectangle(0,270,900,170),Color.White,Color.FromArgb(70,70,70),90f)) g.DrawString("VIOLETA",f,d,95,280); var m=Img.DesdeBitmap(b); m.Dpi=300; return m; } }
  static byte[] Flate(byte[] d){ using(var o=new MemoryStream()){ o.WriteByte(0x78);o.WriteByte(0x9C); using(var z=new DeflateStream(o,CompressionMode.Compress,true)) z.Write(d,0,d.Length); o.Write(new byte[4],0,4); return o.ToArray(); } }
  public static byte[] Pdf(string ver,bool x1a,bool mascara){ var o=new MemoryStream(); Action<string> w=s=>{var b=Encoding.GetEncoding(28591).GetBytes(s);o.Write(b,0,b.Length);};
    w("%PDF-"+ver+"\n"); if(x1a) w("1 0 obj <</GTS_PDFXVersion (PDF/X-1:2001)>> endobj\n"); var px=new byte[40*40*4]; for(int y=10;y<30;y++)for(int x=10;x<30;x++)px[(y*40+x)*4+3]=255; var z=Flate(px);
    w("2 0 obj <</Type/XObject/Subtype/Image/Width 40/Height 40/BitsPerComponent 8/ColorSpace/DeviceCMYK/Filter/FlateDecode/Length "+z.Length+(mascara?"/SMask 3 0 R":"")+">> stream\n"); o.Write(z,0,z.Length); w("\nendstream endobj\n%%EOF"); return o.ToArray(); }
}
class Pruebas {
  static void OK(bool b,string s){ Console.WriteLine((b?"OK   ":"MAL  ")+s); if(!b)Environment.ExitCode=1; }
  static double Negro(Img m,int x0,int y0,int x1,int y1){ int n=0,t=0; for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){t++; if((uint)m.P[y*m.W+x]>>24>200)n++;} return 100.0*n/t; }
  [STAThread] static void Main(string[] a){ Console.OutputEncoding=Encoding.UTF8; string dir=a.Length>0?a[0]:"."; if(a.Length>1){ Muestras.Logo().GuardarPng(a[1]); }
    L.Ingles=false; Imagen(); Pdfs(); AcomodoAlAzar(); FlujoCorel(); PruebaCompleta(); Idiomas(dir); Console.WriteLine(Environment.ExitCode==0?"\nTODO BIEN":"\nHAY ERRORES"); }
  static void Imagen(){ var m=Muestras.Logo(); var r=Proceso.Aplicar(m,new Ajustes{FondoAuto=true}); OK((uint)r.P[5]>>24==0,"borra el fondo de afuera"); OK(Negro(r,2,250,60,350)>99,"conserva el negro de adentro aunque toque el borde de la foto");
    r=Proceso.Aplicar(m,new Ajustes{FondoAuto=true,Clics=new List<Point>{new Point(395,185)}}); OK((uint)r.P[185*r.W+395]>>24==0&&Negro(r,2,250,60,350)>99,"borra un hueco tocándolo");
    foreach(FormaPunto fp in Enum.GetValues(typeof(FormaPunto))){ var g=new Img(600,600); for(int i=0;i<g.P.Length;i++)g.P[i]=(int)(77u<<24); double t=100-Proceso.PorcentajeTransparente(Proceso.Aplicar(g,new Ajustes{Modo=ModoTrama.SoloTransparencias,Forma=fp})); OK(Math.Abs(t-30.2)<1.5,"semitono "+fp+": pedido 30.2%, sale "+t.ToString("0.0")+"%"); }
    r=Proceso.Aplicar(m,new Ajustes{FondoAuto=true,Modo=ModoTrama.PrendaOscura}); OK(r.P.All(c=>(uint)c>>24==0||(uint)c>>24==255),"los semitonos no dejan semitransparencias");
    string f=Path.Combine(Path.GetTempPath(),"violeta_t.png"); r.GuardarPng(f); var v=Img.Abrir(f); OK(v.W==r.W&&v.P.SequenceEqual(r.P)&&(Type.GetType("Mono.Runtime")!=null||Math.Abs(v.Dpi-r.Dpi)<1),"el PNG guarda transparencia y medida"); File.Delete(f); }
  static InformePdf Leer(byte[] d){ string f=Path.Combine(Path.GetTempPath(),"violeta_t.pdf"); File.WriteAllBytes(f,d); try{ return RevisorPdf.Revisar(f); } finally{ File.Delete(f); } }
  static void Pdfs(){ var i=Leer(Muestras.Pdf("1.3",true,false)); OK(i.Mal&&!i.AdmiteTransparencia&&i.ConRecuadroBlanco==1&&i.NormaX=="PDF/X-1","detecta PDF/X-1a con recuadro blanco"); i=Leer(Muestras.Pdf("1.7",false,true)); OK(!i.Mal&&i.ConMascara==1,"aprueba PDF 1.7 con transparencia"); i=Leer(Muestras.Pdf("1.7",false,false)); OK(i.Mal&&i.AdmiteTransparencia,"detecta recuadro blanco aunque el formato sea bueno"); }
  static void AcomodoAlAzar(){ var rn=new Random(3); bool bien=true; for(int t=0;t<200;t++){ var ps=new List<Pieza>(); int n=rn.Next(1,40); for(int i=0;i<n;i++)ps.Add(new Pieza{W=rn.Next(20,300),H=rn.Next(20,300),Id=i}); double lar=Acomodo.Calcular(ps,570,10,t%2==0);
      foreach(var p in ps){ double w=p.Girada?p.H:p.W,h=p.Girada?p.W:p.H; if(p.X<-1e-6||p.X+w>570.001||p.Y<-1e-6||p.Y+h>lar+.001)bien=false; foreach(var q in ps)if(q.Id>p.Id){ double w2=q.Girada?q.H:q.W,h2=q.Girada?q.W:q.H; if(p.X+w+9.99>q.X&&q.X+w2+9.99>p.X&&p.Y+h+9.99>q.Y&&q.Y+h2+9.99>p.Y)bien=false; } } } OK(bien,"200 planchas al azar: nada se superpone ni se sale"); }
  static void FlujoCorel(){
var a=new MApp();var c=new Corel{App=a};
 try{c.RevisarPlancha(150);OK(false,"sin doc");}catch(Exception e){OK(e is AvisoException||e.InnerException is AvisoException,"avisa si no hay archivo: "+e.GetType().Name);}
 c.NuevaPlancha(57,100);var d=a.ActiveDocument;var p=d.ActivePage;d.Unit=3;OK(Math.Abs(p.SizeWidth-570)<.01&&Math.Abs(p.SizeHeight-1000)<.01,"medida");d.Unit=1;
 var v=p.Layers.L.Last();OK(v.Name==Corel.CAPA&&v.Shapes.Count==1&&!v.Printable&&!v.Editable,"violeta abajo, bloqueado, no imprimible");
 var w=p.Layers.L.First(l=>l.Name!=Corel.CAPA);d.Unit=3;var s1=w.Add(0,0,290,216,5);var s2=w.Add(50,50,90,67,5);
 a.ActiveSelectionRange=new Rng();a.ActiveSelectionRange.L.Add(s1);var im=c.TraerSeleccion();OK(Math.Abs(im.Imagen.Dpi-300)<1,"trae a 300 dpi");
 c.MandarImagen(im.Imagen,im,true);d.Unit=3;OK(!w.Shapes.L.Contains(s1)&&w.Shapes.Count==2&&Math.Abs(w.Shapes.L[1].LeftX)<.01&&Math.Abs(w.Shapes.L[1].SizeWidth-290)<.01,"reemplaza en el mismo lugar y tamaño");
 c.Vectorizar(2,60,8,true);OK(w.Shapes.Count==3,"vectoriza");w.Shapes.L.RemoveAt(2);
 a.ActiveSelectionRange=new Rng();a.ActiveSelectionRange.L.Add(s2);Console.WriteLine("  "+c.Acomodar(false,8,10,5,true,false));OK(w.Shapes.Count==9,"8 copias");
 Console.WriteLine("  "+c.Acomodar(true,1,10,5,true,true).Replace("\n"," "));d.Unit=3;OK(w.Shapes.L.All(s=>s.LeftX>=p.LeftX+4.9&&s.RightX<=p.RightX-4.9&&s.TopY<=p.TopY-4.9&&s.BottomY>=p.BottomY+4.9),"todo adentro de la hoja");
 bool so=false;foreach(var x in w.Shapes.L)foreach(var y in w.Shapes.L)if(x!=y&&x.LeftX<y.RightX+9.9&&y.LeftX<x.RightX+9.9&&x.BottomY<y.TopY+9.9&&y.BottomY<x.TopY+9.9)so=true;OK(!so,"sin superponerse, 1 cm de separación");
 OK(Math.Abs(v.Shapes.L[0].SizeHeight-p.SizeHeight)<.01,"violeta sigue el nuevo largo");
 foreach(var l in c.RevisarPlancha(150))Console.WriteLine("  "+l);
 var i=c.ExportarPdf(Path.Combine(Path.GetTempPath(),"violeta_ex.pdf"),false);OK(d.violetasAlExportar==0&&v.Shapes.Count==1&&d.PDFSettings.pdfVersion==9&&d.PDFSettings.ColorMode==0&&!i.Mal,"exporta sin violeta, PDF 1.7, RGB, y lo repone");
 OK(d.g==0&&d.Unit==3,"grupos cerrados y unidad repuesta"); a.ActiveSelectionRange=new Rng(); try{c.TraerSeleccion();OK(false,"");}catch(Exception e){OK(e is AvisoException,"avisa si no hay selección");}}
  static void PruebaCompleta(){ foreach(bool e in new[]{false,true}){ MApp.Estricto=e; var c=new Corel{App=new MApp()}; var r=c.Autoprueba(Path.Combine(Path.GetTempPath(),"violeta_ex.pdf")); OK(r.Count==9&&!r.Exists(x=>x.StartsWith("✖")),"botón de prueba completa"+(e?" con Corel estricto":"")+": "+r[0]); foreach(var x in r)if(x.StartsWith("✖"))Console.WriteLine("     "+x); } MApp.Estricto=false; }
  static IEnumerable<string> Textos(string src){ foreach(var f in Directory.GetFiles(src,"*.cs")) if(!f.EndsWith("Idioma.cs")) foreach(Match m in Regex.Matches(File.ReadAllText(f,Encoding.UTF8),@"\b(?:T|AvisoException|Txt|Tit|Sub|Etq|Accion|Enlace|paso)\(""((?:[^""\\]|\\.)+)""")) yield return m.Groups[1].Value.Replace("\\n","\n").Replace("\\\"","\""); }
  static void Idiomas(string dir){ var t=Textos(Path.Combine(dir,"src")).Distinct().ToList(); var falta=t.Where(x=>!L.Tiene(x)).ToList(); OK(t.Count>80&&falta.Count==0,t.Count+" textos del código con traducción"); foreach(var x in falta)Console.WriteLine("     falta: "+x);
    L.Ingles=true; L.Faltan.Clear(); using(var v=new Ventana()){ v.CreateControl(); } RevisorPdf.Revisar(Guardar()); Ventana.Informe(Leer(Muestras.Pdf("1.3",true,false)),false); Ventana.Informe(Leer(Muestras.Pdf("1.7",false,true)),false); OK(L.Faltan.Count==0,"la ventana en inglés no tiene textos sin traducir"); foreach(var x in L.Faltan)Console.WriteLine("     falta: "+x); L.Ingles=false; }
  static string Guardar(){ string f=Path.Combine(Path.GetTempPath(),"violeta_u.pdf"); File.WriteAllBytes(f,Muestras.Pdf("1.7",false,true)); return f; }
}
