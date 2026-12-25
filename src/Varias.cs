using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Linq; using System.Windows.Forms;
namespace Violeta {
/// Una imagen de la lista, con sus propios ajustes. Los archivos se vuelven a leer cuando hacen falta, para no llenar la memoria.
public class ItemImagen {
  public string Nombre="diseno",Ruta; public Img Mem; public ImagenDeCorel DeCorel; public Ajustes Aj=new Ajustes(); public double AnchoCm=20; /* medida impresa */ public bool MedidaOk; public Bitmap Mini; public string Enviada;
  public Img Cargar(){ var m=Mem; if(m==null){ m=Img.Abrir(Ruta); } m.Dpi=m.W/(AnchoCm/2.54); return m; }
  /// El punto y la linea de corte se calculan para una medida impresa: si nadie la confirmo, hay que preguntar.
  public bool FaltaMedida{get{return !MedidaOk&&(Aj.Corte||Aj.Modo>=ModoTrama.SoloTransparencias);}}
  public double Lpi{get{return Aj.Modo>=ModoTrama.SoloTransparencias?Aj.Lpi:0;}}
  /// Cambia si se toca cualquier ajuste: sirve para saber si lo que esta en Corel sigue al dia.
  public string Clave(){ return string.Join("|",new object[]{Aj.FondoAuto,Aj.Tolerancia,Aj.ComerBorde,Aj.Modo,Aj.Lpi,Aj.Angulo,Aj.Forma,AnchoCm,Aj.Corte?"corte "+Aj.CorteSep+" "+Aj.CorteUnir+" "+Aj.CorteMancha+" "+Aj.CorteHuecos:"",string.Join(";",Aj.Clics.Select(c=>c.X+","+c.Y).ToArray())}); }
  public bool YaEnviada{get{return Enviada!=null&&Enviada==Clave();}}
  public static ItemImagen DesdeArchivo(string f,Ajustes a){ var m=Img.Abrir(f); using(var b=m.ABitmap()) return new ItemImagen{Nombre=Path.GetFileNameWithoutExtension(f),Ruta=f,Aj=a,AnchoCm=Math.Max(1,Math.Min(300,Math.Round(m.W/m.Dpi*2.54,1))),Mini=Miniatura(b)}; }
  public static Bitmap Miniatura(Bitmap b){ float f=Math.Min(1f,150f/Math.Max(b.Width,b.Height)); var r=new Bitmap(Math.Max(1,(int)(b.Width*f)),Math.Max(1,(int)(b.Height*f))); using(var g=Graphics.FromImage(r)){ g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.DrawImage(b,new Rectangle(0,0,r.Width,r.Height)); } return r; }
  public static readonly string[] Extensiones={".png",".jpg",".jpeg",".bmp",".tif",".tiff"};
  /// Acepta archivos y carpetas; de las carpetas toma solo las imagenes.
  public static List<string> Expandir(IEnumerable<string> rutas){ var l=new List<string>(); foreach(var r in rutas) if(Directory.Exists(r)) l.AddRange(Directory.GetFiles(r).Where(f=>Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f=>f,StringComparer.CurrentCultureIgnoreCase)); else l.Add(r); return l; }
  /// Nombre que no pisa ningun archivo existente.
  public static string Libre(string carpeta,string nombre,string fin){ string f=Path.Combine(carpeta,nombre+fin); string ext=Path.GetExtension(fin),sin=fin.Substring(0,fin.Length-ext.Length); for(int i=2;File.Exists(f);i++) f=Path.Combine(carpeta,nombre+sin+"_"+i+ext); return f; }
}
/// Tira de miniaturas: clic para elegir, la X para sacar.
class Tira:Control { public List<ItemImagen> Items=new List<ItemImagen>(); public int Actual=-1; public event Action<int> Elegir,Quitar; readonly HScrollBar barra=new HScrollBar{Dock=DockStyle.Bottom,Visible=false}; int sobre=-1;
  public Tira(){ DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw|ControlStyles.Selectable,true); Controls.Add(barra); barra.ValueChanged+=(s,e)=>Invalidate(); }
  int Celda{get{return (int)(ClientSize.Height*.84);}}
  Rectangle Caja(int i){ return new Rectangle(8+i*(Celda+8)-(barra.Visible?barra.Value:0),6,Celda,ClientSize.Height-(barra.Visible?barra.Height:0)-12); }
  Rectangle Cruz(Rectangle c){ int l=Math.Max(16,Celda/5); return new Rectangle(c.Right-l-2,c.Y+2,l,l); }
  public void Refrescar(bool mostrar){ int total=16+Items.Count*(Celda+8); bool v=total>ClientSize.Width&&ClientSize.Width>0; barra.Visible=v; if(v){ barra.LargeChange=Math.Max(1,ClientSize.Width); barra.SmallChange=Celda; barra.Maximum=total; int mx=Math.Max(0,total-ClientSize.Width); int val=Math.Min(barra.Value,mx); if(mostrar&&Actual>=0){ int x=8+Actual*(Celda+8); if(x-8<val)val=x-8; else if(x+Celda+8>val+ClientSize.Width)val=x+Celda+8-ClientSize.Width; } barra.Value=Math.Max(0,Math.Min(mx,val)); } Invalidate(); }
  protected override void OnResize(EventArgs e){ base.OnResize(e); Refrescar(true); }
  int En(Point p){ for(int i=0;i<Items.Count;i++) if(Caja(i).Contains(p)) return i; return -1; }
  protected override void OnMouseMove(MouseEventArgs e){ int n=En(e.Location); Cursor=n>=0?Cursors.Hand:Cursors.Default; if(n!=sobre){sobre=n;Invalidate();} }
  protected override void OnMouseLeave(EventArgs e){ sobre=-1; Invalidate(); }
  protected override void OnMouseWheel(MouseEventArgs e){ if(barra.Visible) barra.Value=Math.Max(0,Math.Min(barra.Maximum-barra.LargeChange,barra.Value-Math.Sign(e.Delta)*Celda)); }
  protected override void OnMouseDown(MouseEventArgs e){ Focus(); int i=En(e.Location); if(i<0||e.Button!=MouseButtons.Left)return; if(Cruz(Caja(i)).Contains(e.Location)){ if(Quitar!=null)Quitar(i); } else if(i!=Actual&&Elegir!=null)Elegir(i); }
  protected override bool IsInputKey(Keys k){ return k==Keys.Left||k==Keys.Right||base.IsInputKey(k); }
  protected override void OnKeyDown(KeyEventArgs e){ int n=Actual+(e.KeyCode==Keys.Right?1:e.KeyCode==Keys.Left?-1:0); if(n!=Actual&&n>=0&&n<Items.Count&&Elegir!=null)Elegir(n); base.OnKeyDown(e); }
  protected override void OnPaint(PaintEventArgs e){ var g=e.Graphics; g.Clear(Color.FromArgb(236,232,245)); g.InterpolationMode=InterpolationMode.HighQualityBilinear; g.SmoothingMode=SmoothingMode.AntiAlias; using(var fu=new Font("Segoe UI",8f)) using(var fx=new Font("Segoe UI",8.5f,FontStyle.Bold))
    for(int i=0;i<Items.Count;i++){ var c=Caja(i); if(c.Right<0||c.X>Width)continue; var it=Items[i]; int t=fu.Height+4; var a=new Rectangle(c.X,c.Y,c.Width,c.Height-t); using(var br=new SolidBrush(Color.FromArgb(150,60,255))) g.FillRectangle(br,a);
      if(it.Mini!=null){ float f=Math.Min((a.Width-8f)/it.Mini.Width,(a.Height-8f)/it.Mini.Height); g.DrawImage(it.Mini,new RectangleF(a.X+(a.Width-it.Mini.Width*f)/2,a.Y+(a.Height-it.Mini.Height*f)/2,it.Mini.Width*f,it.Mini.Height*f)); }
      if(i==Actual) using(var p=new Pen(Color.FromArgb(32,27,48),3)) g.DrawRectangle(p,a.X+1,a.Y+1,a.Width-3,a.Height-3);
      if(it.YaEnviada){ int l=Cruz(c).Width; var q=new Rectangle(a.X+3,a.Y+3,l,l); using(var br=new SolidBrush(Color.FromArgb(20,130,70))) g.FillEllipse(br,q); TextRenderer.DrawText(g,"✓",fx,q,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding); }
      if(i==sobre||i==Actual){ var q=Cruz(c); using(var br=new SolidBrush(Color.FromArgb(32,27,48))) g.FillEllipse(br,q); TextRenderer.DrawText(g,"×",fx,q,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding); }
      TextRenderer.DrawText(g,it.Nombre,fu,new Rectangle(c.X,c.Bottom-t+2,c.Width,t),Color.FromArgb(50,45,70),TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix); } }
}
}
