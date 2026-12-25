using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Threading;
using System.Threading.Tasks; using System.Windows.Forms; using System.Runtime.InteropServices; using System.Diagnostics;
[assembly: System.Reflection.AssemblyTitle("Violeta")] [assembly: System.Reflection.AssemblyVersion("0.2.2.0")] [assembly: System.Reflection.AssemblyProduct("Violeta")]
namespace Violeta {
static class Programa {
  [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
  [STAThread] static void Main(string[] a){ try{SetProcessDPIAware();}catch{} FiltroOle.Activar();
    Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
    Application.ThreadException+=(s,e)=>Ventana.Error(null,e.Exception); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
    L.Iniciar(); var v=new Ventana(); if(a.Length>0) v.Shown+=(s,e)=>v.AbrirArgumento(a); Ctx=new ApplicationContext(v); Application.Run(Ctx); }
  public static ApplicationContext Ctx; }
/// Si Corel esta ocupado, espera y reintenta en vez de fallar.
[ComImport,Guid("00000016-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IOleMessageFilter {
  [PreserveSig] int HandleInComingCall(int t,IntPtr h,int k,IntPtr i); [PreserveSig] int RetryRejectedCall(IntPtr h,int k,int r); [PreserveSig] int MessagePending(IntPtr h,int k,int p); }
class FiltroOle:IOleMessageFilter { [DllImport("ole32.dll")] static extern int CoRegisterMessageFilter(IOleMessageFilter n,out IOleMessageFilter o);
  public static void Activar(){ try{ IOleMessageFilter o; CoRegisterMessageFilter(new FiltroOle(),out o);}catch{} }
  public int HandleInComingCall(int t,IntPtr h,int k,IntPtr i){return 0;} public int RetryRejectedCall(IntPtr h,int k,int r){return k<60000&&r==2?200:-1;} public int MessagePending(IntPtr h,int k,int p){return 2;} }

class Lienzo:Control { Bitmap b; Bitmap mini; public Color Prenda=Color.FromArgb(150,60,255); float z=1; PointF o; Point bajo; bool arr,movio; public bool Borrar; public event Action<Point> Toque; public string Vacio="";
  public Lienzo(){ DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw|ControlStyles.Selectable,true); AllowDrop=true; }
  public void Poner(Bitmap n,bool encajar){ if(b!=null)b.Dispose(); if(mini!=null){mini.Dispose();mini=null;} 
    if(b!=null&&n!=null&&!encajar){ } b=n; if(n!=null){ int mx=Math.Max(n.Width,n.Height); if(mx>1400){ float f=1400f/mx; mini=new Bitmap(Math.Max(1,(int)(n.Width*f)),Math.Max(1,(int)(n.Height*f))); using(var g=Graphics.FromImage(mini)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(n,new Rectangle(0,0,mini.Width,mini.Height));} } if(encajar)Encajar(); } Invalidate(); }
  // Coordenadas relativas (0..1 del ancho), asi no salta si la imagen cambia de resolucion.
  public void Encajar(){ if(b==null)return; z=Math.Min((Width-30f),(Height-30f)*b.Width/b.Height); o=new PointF((Width-z)/2,(Height-z*b.Height/b.Width)/2); Invalidate(); }
  protected override void OnMouseWheel(MouseEventArgs e){ if(b==null)return; float n=Math.Max(60,Math.Min(z*(e.Delta>0?1.25f:.8f),b.Width*12f)); o=new PointF(e.X-(e.X-o.X)*n/z,e.Y-(e.Y-o.Y)*n/z); z=n; Invalidate(); }
  protected override void OnMouseEnter(EventArgs e){ base.OnMouseEnter(e); if(b!=null&&FindForm()!=null&&FindForm().ContainsFocus)Focus(); }
  protected override void OnMouseDown(MouseEventArgs e){ Focus(); bajo=e.Location; arr=true; movio=false; }
  protected override void OnMouseMove(MouseEventArgs e){ Cursor=Borrar&&b!=null?Cursors.Cross:Cursors.Default; if(!arr||b==null)return; if(!movio&&Math.Abs(e.X-bajo.X)+Math.Abs(e.Y-bajo.Y)<5)return; movio=true; o=new PointF(o.X+e.X-bajo.X,o.Y+e.Y-bajo.Y); bajo=e.Location; Invalidate(); }
  protected override void OnMouseUp(MouseEventArgs e){ if(arr&&!movio&&Borrar&&b!=null&&Toque!=null&&e.Button==MouseButtons.Left){ float fx=(e.X-o.X)/z, fy=(e.Y-o.Y)/(z*b.Height/b.Width); if(fx>=0&&fx<1&&fy>=0&&fy<1)Toque(new Point((int)(fx*1000000),(int)(fy*1000000))); } arr=false; }
  protected override void OnPaint(PaintEventArgs e){ var g=e.Graphics; g.Clear(b==null?Color.FromArgb(243,241,248):Prenda);
    if(b==null){ using(var f=new Font("Segoe UI",11)) TextRenderer.DrawText(g,Vacio,f,ClientRectangle,Color.FromArgb(110,105,125),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak); return; }
    bool chico=mini!=null&&z<mini.Width; g.InterpolationMode=z>b.Width*2?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBilinear; g.PixelOffsetMode=PixelOffsetMode.Half; g.DrawImage(chico?mini:b,new RectangleF(o.X,o.Y,z,z*b.Height/b.Width)); } }

public class Ventana:Form {
  static readonly Color Osc=Color.FromArgb(32,27,48),Vio=Color.FromArgb(124,58,237),Gris=Color.FromArgb(95,90,110),Claro=Color.FromArgb(250,249,253);
  readonly Corel corel; Panel cont; readonly List<Button> nav=new List<Button>(); readonly List<Control> pags=new List<Control>(); Label estado; ToolTip tip=new ToolTip{AutoPopDelay=20000};
  // paso 2
  Lienzo lienzo; Img orig,res; ImagenDeCorel deCorel; Ajustes aj=new Ajustes(); System.Windows.Forms.Timer espera; int turno; Label info; ComboBox cTrama,cForma,cVer; TrackBar tTol,tComer,tLpi,tAng; CheckBox kBorrar,kReemp; Label lTol,lComer,lLpi,lAng,ayudaTrama; Panel pTrama; string nombre="diseno"; bool encajar; NumericUpDown nAncho; Panel pAncho; RadioButton rTex,rUv; bool procesando;
  public Ventana():this(null){}
  Ventana(Ventana v){ corel=v==null?new Corel():v.corel;
    SuspendLayout(); Text="Violeta 0.2.2 · "+L.T("versión de prueba"); Font=new Font("Segoe UI",9.5f); BackColor=Claro; ClientSize=new Size(1120,740); MinimumSize=new Size(960,640); StartPosition=FormStartPosition.CenterScreen; AutoScaleDimensions=new SizeF(96,96); AutoScaleMode=AutoScaleMode.Dpi;
    try{ Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
    cont=new Panel{Dock=DockStyle.Fill,BackColor=Claro}; var izq=new Panel{Dock=DockStyle.Left,Width=214,BackColor=Osc}; Controls.Add(cont); Controls.Add(izq);
    var logo=new Label{Text="Violeta",ForeColor=Color.White,Font=new Font("Segoe UI",16,FontStyle.Bold),Dock=DockStyle.Top,Height=62,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(14,0,0,0)};
    var abajo=new Panel{Dock=DockStyle.Bottom,Height=194,BackColor=Osc}; estado=new Label{ForeColor=Color.FromArgb(205,198,225),Bounds=new Rectangle(14,2,190,52),Text=corel.Estado(),AutoEllipsis=true,Font=new Font("Segoe UI",8.5f)}; abajo.Controls.Add(estado);
    abajo.Controls.Add(Enlace("Conectar con Corel",14,56,()=>{ corel.Conectar(); })); var arriba=new CheckBox{Text=L.T("Siempre visible"),ForeColor=Color.White,Bounds=new Rectangle(14,80,180,24),FlatStyle=FlatStyle.Flat}; arriba.CheckedChanged+=(s,e)=>TopMost=arriba.Checked; abajo.Controls.Add(arriba);
    abajo.Controls.Add(Enlace("Acceso en el escritorio",14,106,Acceso)); abajo.Controls.Add(Enlace("Ver registro de errores",14,126,()=>{ Registro.Anotar("registro abierto"); Process.Start("notepad.exe","\""+Registro.Ruta+"\""); }));
    abajo.Controls.Add(Enlace("Probar todo con Corel",14,146,ProbarTodo)); abajo.Controls.Add(Enlace("English",14,166,CambiarIdioma));
    var lista=new Panel{Dock=DockStyle.Fill,BackColor=Osc}; izq.Controls.Add(lista); izq.Controls.Add(abajo); izq.Controls.Add(logo);
    string[] t={"1  Nueva plancha","2  Preparar imagen","3  Vectorizar","4  Acomodar","5  Exportar","✓  Revisar un PDF"}; for(int i=0;i<t.Length;i++){ int k=i; var b=new Button{Text=L.T(t[i]),FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Osc,TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(0,6+i*46,214,44),Padding=new Padding(12,0,0,0),Font=new Font("Segoe UI",10.5f),UseVisualStyleBackColor=false}; b.FlatAppearance.BorderSize=0; b.FlatAppearance.MouseOverBackColor=Color.FromArgb(62,52,92); b.Click+=(s,e)=>Ir(k); lista.Controls.Add(b); nav.Add(b); }
    pags.Add(PagPlancha()); pags.Add(PagImagen()); pags.Add(PagVector()); pags.Add(PagAcomodar()); pags.Add(PagExportar()); pags.Add(PagPdf()); foreach(var p in pags){ p.Dock=DockStyle.Fill; p.Visible=false; cont.Controls.Add(p); }
    ResumeLayout(false); PerformLayout(); Ir(0); if(v!=null) Heredar(v); }
  /// Abre la ventana en el otro idioma sin perder la imagen ni los ajustes.
  void CambiarIdioma(){ L.Poner(L.Ingles?"es":"en"); var n=new Ventana(this); n.StartPosition=FormStartPosition.Manual; n.Bounds=Bounds; n.TopMost=TopMost; if(Programa.Ctx!=null)Programa.Ctx.MainForm=n; n.Show(); Close(); }
  void Heredar(Ventana v){ rUv.Checked=v.rUv.Checked; tTol.Value=v.tTol.Value; tComer.Value=v.tComer.Value; tLpi.Value=v.tLpi.Value; tAng.Value=v.tAng.Value; cTrama.SelectedIndex=v.cTrama.SelectedIndex; cForma.SelectedIndex=v.cForma.SelectedIndex; cVer.SelectedIndex=v.cVer.SelectedIndex;
    if(v.orig!=null){ var a=v.aj.Copia(); nombre=v.nombre; Poner(v.orig,v.deCorel); aj=a; Recalcular(); } Ir(v.pags.FindIndex(p=>p.Visible)); estado.Text=corel.Estado(); }
  public void AbrirArgumento(string[] a){ int n; if(int.TryParse(a[0],out n)){ Ir(n); if(a.Length>1){ if(n==1){ CargarArchivo(a[1]); if(a.Length>2){ aj.FondoAuto=true; cTrama.SelectedIndex=int.Parse(a[2]); Recalcular(); } } if(n==5) RevisarArchivo(a[1]); } } else if(File.Exists(a[0])){ if(a[0].EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)){Ir(5);RevisarArchivo(a[0]);} else {Ir(1);CargarArchivo(a[0]);} } }
  void Ir(int k){ for(int i=0;i<pags.Count;i++){ pags[i].Visible=i==k; nav[i].BackColor=i==k?Vio:Osc; } }

  // ---- ayudas de interfaz ----
  LinkLabel Enlace(string t,int x,int y,Action a){ var l=new LinkLabel{Text=L.T(t),Location=new Point(x,y),AutoSize=true,LinkColor=Color.FromArgb(190,170,255),ActiveLinkColor=Color.White,Font=new Font("Segoe UI",9)}; l.LinkClicked+=(s,e)=>Hacer(a); return l; }
  void Hacer(Action a){ Cursor=Cursors.WaitCursor; try{a();} catch(Exception e){ Error(this,e);} finally{ Cursor=Cursors.Default; estado.Text=corel.Estado(); } }
  public static void Error(Form f,Exception e){ while(e is System.Reflection.TargetInvocationException&&e.InnerException!=null)e=e.InnerException; if(e is AvisoException){ MessageBox.Show(f,e.Message,"Violeta",MessageBoxButtons.OK,MessageBoxIcon.Information); return; }
    Registro.Anotar(e.ToString()); MessageBox.Show(f,L.T("No se pudo completar.\n\n{0}\n\nQuedó anotado en \"Ver registro de errores\".",e.Message),"Violeta",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
  static Button Boton(string t,bool fuerte,int w){ var b=new Button{Text=L.T(t),Width=w,Height=36,FlatStyle=FlatStyle.Flat,BackColor=fuerte?Vio:Color.White,ForeColor=fuerte?Color.White:Color.FromArgb(50,40,80),Margin=new Padding(0,4,8,4),UseVisualStyleBackColor=false}; b.FlatAppearance.BorderColor=fuerte?Vio:Color.FromArgb(200,192,220); return b; }
  Button Accion(string t,bool f,int w,Action a){ var b=Boton(t,f,w); b.Click+=(s,e)=>Hacer(a); return b; }
  static Label Txt(string t,int w,bool gris){ return new Label{Text=L.T(t),AutoSize=true,MaximumSize=new Size(w,0),ForeColor=gris?Gris:Color.FromArgb(35,30,50),Margin=new Padding(0,4,0,4)}; }
  static Label Tit(string t){ return new Label{Text=L.T(t),AutoSize=true,Font=new Font("Segoe UI",17,FontStyle.Bold),ForeColor=Osc,Margin=new Padding(0,0,0,2)}; }
  static Label Sub(string t){ return new Label{Text=L.T(t),AutoSize=true,Font=new Font("Segoe UI",10.5f,FontStyle.Bold),ForeColor=Osc,Margin=new Padding(0,14,0,2)}; }
  static FlowLayoutPanel Col(){ return new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(28,22,20,20)}; }
  static FlowLayoutPanel Fila(params Control[] c){ var f=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=new Padding(0,4,0,4)}; f.Controls.AddRange(c); return f; }
  static NumericUpDown Num(decimal v,decimal a,decimal b,int dec){ return new NumericUpDown{Minimum=a,Maximum=b,DecimalPlaces=dec,Value=v,Width=84,Margin=new Padding(0,3,14,3)}; }
  static Label Etq(string t){ return new Label{Text=L.T(t),AutoSize=true,Margin=new Padding(0,7,8,3)}; }
  static ComboBox Combo(int w,params string[] o){ var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=w,Margin=new Padding(0,3,8,3)}; foreach(var x in o) c.Items.Add(L.T(x)); c.SelectedIndex=0; return c; }

  // ---- 1 ----
  Control PagPlancha(){ var p=Col(); var w=Num(57,5,300,1); var h=Num(100,5,2000,0); rTex=new RadioButton{Text=L.T("Textil (remeras y ropa)"),Checked=true,AutoSize=true,Margin=new Padding(0,4,20,4)}; rUv=new RadioButton{Text=L.T("UV (stickers para vasos, vidrio, etc.)"),AutoSize=true,Margin=new Padding(0,4,0,4)};
    var nota=Txt("",620,true); EventHandler ev=(s,e)=>{ nota.Text=rUv.Checked?L.T("En UV no se usan semitonos para ahorrar tinta. El blanco y el barniz los suele agregar el taller: preguntale cómo los quiere."):L.T("En textil conviene que no haya partes semitransparentes: en el paso 2 se pasan a semitonos."); if(cTrama!=null&&rUv.Checked&&cTrama.SelectedIndex>1)cTrama.SelectedIndex=1; }; rTex.CheckedChanged+=ev; ev(null,null);
    p.Controls.AddRange(new Control[]{Tit("Nueva plancha"),Txt("Crea una hoja en Corel con fondo violeta para ver enseguida si un logo tiene recuadro blanco o le falta una parte. El violeta no sale en el PDF.",640,true),
      Sub("¿Qué tipo de DTF es?"),Fila(rTex,rUv),nota,Sub("Medida (preguntale al taller qué ancho usa)"),Fila(Etq("Ancho en cm"),w,Etq("Largo en cm"),h),Txt("Si no sabés el largo, dejá 100: el paso 4 lo ajusta solo.",640,true),
      Fila(Accion("Crear la plancha en Corel",true,230,()=>corel.NuevaPlancha((double)w.Value,(double)h.Value))),Sub("¿Ya tenés la plancha armada?"),Fila(Accion("Ponerle fondo violeta a la que tengo abierta",false,320,()=>corel.AgregarVioleta()))}); return p; }

  // ---- 2 ----
  static TrackBar Barra(int a,int b,int v,int w){ return new TrackBar{Minimum=a,Maximum=b,Value=v,Width=w,Height=30,TickStyle=TickStyle.None,AutoSize=false,Margin=new Padding(0,0,0,2)}; }
  Control PagImagen(){ var p=new Panel(); var c=Col(); c.Dock=DockStyle.Left; c.Width=352; c.Padding=new Padding(20,16,6,16); const int A=300;
    lienzo=new Lienzo{Dock=DockStyle.Fill,Vacio=L.T("Traé una imagen desde Corel,\no arrastrá acá un JPG o PNG.\n\nRueda del mouse: acercar. Arrastrar: mover.")}; 
    info=new Label{Dock=DockStyle.Bottom,Height=30,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,0,0),BackColor=Color.White,ForeColor=Gris}; p.Controls.Add(lienzo); p.Controls.Add(info); p.Controls.Add(c);
    lienzo.DragEnter+=(s,e)=>{ if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy; }; lienzo.DragDrop+=(s,e)=>{ var f=(string[])e.Data.GetData(DataFormats.FileDrop); Hacer(()=>CargarArchivo(f[0])); };
    lienzo.Toque+=q=>{ if(orig==null)return; aj.Clics.Add(new Point(Math.Min(orig.W-1,(int)(q.X/1e6*orig.W)),Math.Min(orig.H-1,(int)(q.Y/1e6*orig.H)))); Recalcular(); };
    lTol=Etq(""); lComer=Etq(""); lLpi=Etq(""); lAng=Etq(""); tTol=Barra(3,140,40,A); tComer=Barra(0,5,1,A); tLpi=Barra(15,65,35,A); tAng=Barra(0,90,22,A);
    kBorrar=new CheckBox{Text=L.T("Borrar tocando la imagen"),AutoSize=true}; kBorrar.CheckedChanged+=(s,e)=>lienzo.Borrar=kBorrar.Checked; tip.SetToolTip(kBorrar,L.T("Para huecos que quedaron con fondo, por ejemplo adentro de una letra O."));
    cTrama=Combo(A,"No tocar","Bordes duros (sin partes semitransparentes)","Semitonos solo en lo semitransparente","Semitonos para prenda negra u oscura","Semitonos para prenda blanca o clara"); cForma=Combo(150,"Redondo","Elipse","Línea","Rombo"); ayudaTrama=Txt("",A,true);
    nAncho=Num(20,1,300,1); pAncho=Fila(Etq("Ancho final en cm"),nAncho); nAncho.ValueChanged+=(s,e)=>{ if(orig!=null&&deCorel==null){ orig.Dpi=orig.W/((double)nAncho.Value/2.54); Cambio(); } }; pAncho.Visible=false;
    pTrama=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoSize=true,Margin=new Padding(0)}; pTrama.Controls.AddRange(new Control[]{lLpi,tLpi,lAng,tAng,Fila(Etq("Forma del punto"),cForma)});
    EventHandler ev=(s,e)=>{ if(rUv!=null&&rUv.Checked&&cTrama.SelectedIndex>1){ cTrama.SelectedIndex=1; return; } Textos(); Cambio(); }; foreach(var t in new[]{tTol,tComer,tLpi,tAng})t.ValueChanged+=ev; cTrama.SelectedIndexChanged+=ev; cForma.SelectedIndexChanged+=ev;
    cVer=Combo(150,"Violeta (control)","Remera negra","Remera blanca","Remera roja","Remera azul","Gris"); var cs=new[]{Color.FromArgb(150,60,255),Color.FromArgb(18,18,18),Color.White,Color.FromArgb(190,25,35),Color.FromArgb(25,50,120),Color.FromArgb(150,150,150)}; cVer.SelectedIndexChanged+=(s,e)=>{lienzo.Prenda=cs[cVer.SelectedIndex];lienzo.Invalidate();};
    kReemp=new CheckBox{Text=L.T("Reemplazar la original en Corel"),Checked=true,AutoSize=true};
    c.Controls.AddRange(new Control[]{Tit("Preparar imagen"),Fila(Accion("Traer de Corel",true,146,Traer),Accion("Abrir archivo…",false,146,Abrir)),pAncho,Fila(Etq("Ver sobre"),cVer),
      Sub("A · Quitar el fondo"),Fila(Accion("Quitar fondo automático",true,200,()=>{ Necesito(); aj.FondoAuto=true; Recalcular(); })),lTol,tTol,lComer,tComer,kBorrar,Fila(Accion("Deshacer toque",false,146,()=>{ if(aj.Clics.Count>0){aj.Clics.RemoveAt(aj.Clics.Count-1);Recalcular();} }),Accion("Empezar de nuevo",false,146,()=>{ aj.FondoAuto=false;aj.Clics.Clear();cTrama.SelectedIndex=0;Recalcular(); })),
      Sub("B · Semitonos (puntitos)"),cTrama,ayudaTrama,pTrama,Sub("C · Listo"),kReemp,Fila(Accion("Mandar a Corel",true,146,Mandar),Accion("Guardar PNG…",false,146,Guardar))});
    espera=new System.Windows.Forms.Timer{Interval=220}; espera.Tick+=(s,e)=>{espera.Stop();Recalcular();}; Textos(); return p; }
  void Textos(){ lTol.Text=L.T("Cuánto borra: {0}",tTol.Value)+(tTol.Value<25?L.T(" (poco)"):tTol.Value>80?L.T(" (mucho)"):""); lComer.Text=L.T("Recortar el borde: {0} px",tComer.Value); lLpi.Text=L.T("Tamaño del punto: {0} ({1} lpi)",tLpi.Value<28?L.T("grande"):tLpi.Value>45?L.T("chico"):L.T("medio"),tLpi.Value); lAng.Text=L.T("Ángulo: {0}°",tAng.Value); int k=cTrama.SelectedIndex; pTrama.Visible=k>=2;
    ayudaTrama.Text=L.T(new[]{"Deja la imagen como está.","Todo queda pintado o vacío. Ideal para logos y para UV.","Convierte sombras y degradés suaves en puntitos. Lo demás no cambia.","Lo oscuro queda en puntitos o vacío y se ve la tela negra. Ahorra tinta y queda más blando. ¡No usar en telas claras!","Lo claro queda en puntitos o vacío y se ve la tela blanca. ¡No usar en telas oscuras!"}[k]); }
  void Necesito(){ if(orig==null) throw new AvisoException("Primero traé una imagen: tocá \"Traer de Corel\" o \"Abrir archivo\"."); }
  void Cambio(){ if(orig==null)return; espera.Stop(); espera.Start(); }
  void Poner(Img m,ImagenDeCorel d){ orig=m; res=m; deCorel=d; aj=new Ajustes(); encajar=true; kReemp.Enabled=d!=null; pAncho.Visible=d==null; if(d==null) nAncho.Value=(decimal)Math.Max(1,Math.Min(300,m.W/m.Dpi*2.54)); Recalcular(); }
  void Traer(){ var d=corel.TraerSeleccion(); nombre="diseno"; Poner(d.Imagen,d); }
  void Abrir(){ using(var o=new OpenFileDialog{Filter=L.T("Imágenes")+"|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff"}) if(o.ShowDialog(this)==DialogResult.OK) CargarArchivo(o.FileName); }
  void CargarArchivo(string f){ Img m; try{ m=Img.Abrir(f);}catch(ArgumentException){ throw new AvisoException("Ese archivo no es una imagen que pueda abrir. Usá JPG, PNG, BMP o TIF."); } nombre=Path.GetFileNameWithoutExtension(f); Poner(m,null); }
  void Recalcular(){ if(orig==null)return; aj.Tolerancia=tTol.Value; aj.ComerBorde=tComer.Value; aj.Lpi=tLpi.Value; aj.Angulo=tAng.Value==22?22.5:tAng.Value; aj.Modo=(ModoTrama)cTrama.SelectedIndex; aj.Forma=(FormaPunto)cForma.SelectedIndex;
    int n=++turno; if(procesando)return; procesando=true; var o=orig; var a=aj.Copia(); info.Text=L.T("Procesando…"); var ui=SynchronizationContext.Current;
    Task.Run(()=>{ Img r=null; Bitmap b=null; double tr=0; Exception er=null; try{ r=Proceso.Aplicar(o,a); tr=Proceso.PorcentajeTransparente(r); b=r.ABitmap(); }catch(Exception e){er=e;} ui.Post(_=>{ procesando=false; if(IsDisposed)return; if(er!=null){ info.Text=L.T("No se pudo procesar."); Error(this,er); return; } if(n!=turno){ b.Dispose(); Recalcular(); return; }
      res=r; lienzo.Poner(b,encajar); encajar=false; double cm=r.W/r.Dpi*2.54; info.Text=L.T("{5}{2:0.0} cm a {3:0} dpi  ·  {0} × {1} px  ·  {4:0}% transparente",r.W,r.H,cm,o.Dpi,tr,o.Dpi<150?L.T("⚠ Poca calidad: "):""); info.ForeColor=o.Dpi<150?Color.FromArgb(180,80,0):Gris; },null); }); }
  void Listo(){ Necesito(); if(procesando||espera.Enabled) throw new AvisoException("Todavía se está procesando la imagen. Esperá un segundo y probá de nuevo."); }
  void Mandar(){ Listo(); corel.MandarImagen(res,deCorel,deCorel!=null&&kReemp.Checked&&kReemp.Enabled); kReemp.Enabled=false; deCorel=null; info.Text=L.T("Listo: ya está en Corel. Si no te gusta, Ctrl+Z en Corel."); }
  void Guardar(){ Listo(); using(var s=new SaveFileDialog{Filter=L.T("PNG con transparencia|*.png"),FileName=nombre+L.T("_sin_fondo.png")}) if(s.ShowDialog(this)==DialogResult.OK){ res.GuardarPng(s.FileName); info.Text=L.T("Guardado: {0}",Path.GetFileName(s.FileName)); } }

  // ---- 3 ----
  Control PagVector(){ var p=Col(); var t=Combo(360,"Logo simple (pocos colores planos)","Logo con más detalle","Texto o dibujo de un solo color"); int[] tipos={2,3,1}; var d=Barra(0,100,60,360); var ld=Etq(""); EventHandler det=(s,e)=>ld.Text=L.T("Detalle: {0}%",d.Value); d.ValueChanged+=det; det(null,null); var col=Num(0,0,64,0); var f=new CheckBox{Text=L.T("Sacar también el fondo de alrededor"),Checked=true,AutoSize=true};
    p.Controls.AddRange(new Control[]{Tit("Vectorizar"),Txt("Convierte una foto de un logo en formas que no pierden calidad al agrandarlas. Usa la herramienta PowerTRACE del propio Corel.",640,true),Sub("¿Qué es?"),t,ld,d,Fila(Etq("Cantidad de colores (0 = que decida Corel)"),col),f,Fila(Accion("Vectorizar lo seleccionado en Corel",true,280,()=>corel.Vectorizar(tipos[t.SelectedIndex],d.Value,(int)col.Value,f.Checked))),
      Txt("El vector aparece encima de la foto, que no se borra: movelo y compará.\n\n• Textos: si quedan deformados, escribilos de nuevo con una letra parecida.\n• Fotos y degradés: mejor no vectorizar, usá el paso 2.",640,true)}); return p; }
  // ---- 4 ----
  Control PagAcomodar(){ var p=Col(); var n=Num(1,1,500,0); var sep=Num(10,0,100,0); var mar=Num(5,0,100,0); var g=new CheckBox{Text=L.T("Puede girar los diseños para que entren más"),Checked=true,AutoSize=true}; var l=new CheckBox{Text=L.T("Ajustar el largo de la plancha a lo que ocupan"),Checked=true,AutoSize=true}; Action<bool,int> a=(todo,c)=>MessageBox.Show(this,corel.Acomodar(todo,c,(double)sep.Value,(double)mar.Value,g.Checked,l.Checked),"Violeta");
    p.Controls.AddRange(new Control[]{Tit("Acomodar"),Txt("Ubica los diseños en la plancha para gastar menos largo. Antes, agrupá cada diseño con Ctrl+G para que no se desarme.",640,true),Sub("Opciones"),Fila(Etq("Separación en mm"),sep,Etq("Margen en mm"),mar),g,l,
      Sub("Repetir un diseño"),Fila(Etq("Cantidad total de cada uno"),n,Accion("Repetir y acomodar lo seleccionado",true,280,()=>a(false,(int)n.Value))),Txt("Se ubica desde arriba: usalo en una plancha donde no haya otra cosa, o después tocá \"Acomodar toda la plancha\".",640,true),
      Sub("Ordenar todo"),Fila(Accion("Acomodar toda la plancha",true,240,()=>a(true,1))),Txt("Acomoda por rectángulos: no encaja una pieza en el hueco de otra. Si no te gusta, Ctrl+Z en Corel.",640,true)}); return p; }
  // ---- 5 ----
  Control PagExportar(){ var p=Col(); var c=Combo(330,"RGB (recomendado)","CMYK (solo si el taller lo pide)"); var r=Txt("",640,false); r.Font=new Font("Segoe UI",10.5f);
    p.Controls.AddRange(new Control[]{Tit("Exportar"),Txt("Primero revisá y después exportá. El PDF sale siempre con transparencia (PDF 1.7) y sin el fondo violeta.",640,true),Fila(Accion("1. Revisar la plancha",false,200,()=>{ r.Text=string.Join("\n\n",corel.RevisarPlancha(150).ToArray()); })),Fila(Etq("Colores"),c),
      Fila(Accion("2. Exportar el PDF…",true,200,()=>{ using(var s=new SaveFileDialog{Filter="PDF|*.pdf",FileName=L.T("Plancha_DTF.pdf")}) if(s.ShowDialog(this)==DialogResult.OK) r.Text=Informe(corel.ExportarPdf(s.FileName,c.SelectedIndex==1),true); })),r}); return p; }
  public static string Informe(InformePdf i,bool nuevo){ var s=L.T(i.Mal?"✖ NO LO MANDES A IMPRIMIR TODAVÍA":"✔ El PDF está bien para mandar, por lo que se puede controlar acá")+"\n\n"; string v=i.Version+(i.NormaX!=""?" ("+i.NormaX+")":"");
    s+=L.T(i.AdmiteTransparencia?"✔ Formato: PDF {0}, admite transparencia.":"✖ Formato: PDF {0}, NO admite transparencia: lo transparente se vuelve blanco.",v)+"\n\n";
    if(i.ConRecuadroBlanco>0) s+=L.T("✖ {0} de {1} imágenes tienen fondo blanco de verdad: se van a imprimir con el recuadro.",i.ConRecuadroBlanco,i.Imagenes)+"\n\n"; else if(i.Imagenes>i.NoLeidas) s+=L.T("✔ No encontré imágenes con recuadro blanco ({0} revisadas).",i.Imagenes-i.NoLeidas)+"\n\n";
    if(i.NoLeidas>0) s+=L.T("⚠ {0} imágenes no las pude leer: miralas vos.",i.NoLeidas)+"\n\n"; if(!i.AdmiteTransparencia&&!nuevo) s+=L.T("Cómo se arregla: abrí el archivo de Corel (.cdr) y exportalo desde el paso 5.")+"\n\n"; return s+L.T("Pesa {0:0.0} MB. Para estar seguro, miralo también importado sobre un fondo violeta.",i.Mb); }
  // ---- 6 ----
  Label rPdf; Control PagPdf(){ var p=Col(); p.AllowDrop=true; rPdf=Txt("",640,false); rPdf.Font=new Font("Segoe UI",10.5f); p.DragEnter+=(s,e)=>{ if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy; }; p.DragDrop+=(s,e)=>{ var f=(string[])e.Data.GetData(DataFormats.FileDrop); Hacer(()=>RevisarArchivo(f[0])); };
    p.Controls.AddRange(new Control[]{Tit("Revisar un PDF"),Txt("Controla cualquier PDF antes de mandarlo a imprimir: si admite transparencia y si hay imágenes con fondo blanco. No hace falta tener Corel abierto. También podés arrastrar el archivo acá.",640,true),Fila(Accion("Elegir PDF…",true,160,()=>{ using(var o=new OpenFileDialog{Filter="PDF|*.pdf"}) if(o.ShowDialog(this)==DialogResult.OK) RevisarArchivo(o.FileName); })),rPdf}); return p; }
  void RevisarArchivo(string f){ var i=RevisorPdf.Revisar(f); rPdf.Text=Path.GetFileName(f)+"\n\n"+Informe(i,false); rPdf.ForeColor=i.Mal?Color.FromArgb(170,30,30):Color.FromArgb(20,110,60); }
  void ProbarTodo(){ if(MessageBox.Show(this,L.T("Voy a crear un archivo nuevo en Corel y probar ahí todos los pasos con un dibujo inventado. No toca tus otros archivos.\n\nEn el escritorio queda \"Violeta_prueba.pdf\"."),"Violeta",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK) return;
    var r=corel.Autoprueba(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Violeta_prueba.pdf")); string t=string.Join("\n",r.ToArray()); MessageBox.Show(this,t+"\n\n"+L.T("El detalle quedó en \"Ver registro de errores\". El archivo de prueba podés cerrarlo sin guardar."),"Violeta",MessageBoxButtons.OK,r.Exists(x=>x.StartsWith("✖"))?MessageBoxIcon.Warning:MessageBoxIcon.Information); }
  void Acceso(){ dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic l=sh.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Violeta.lnk")); l.TargetPath=Application.ExecutablePath; l.WorkingDirectory=Path.GetDirectoryName(Application.ExecutablePath); l.Save(); MessageBox.Show(this,L.T("Listo, quedó en el escritorio. No muevas la carpeta del programa."),"Violeta"); }
}
}
