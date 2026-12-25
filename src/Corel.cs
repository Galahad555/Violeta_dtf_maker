using System; using System.Collections.Generic; using System.Diagnostics; using System.Reflection; using System.IO; using System.Linq;
namespace Violeta {
public class ImagenDeCorel { public Img Imagen; public double X,Y,W,H; public object Original; }
/// Todo lo que se habla con CorelDRAW. Trabaja en milimetros.
public class Corel {
  public const string CAPA="VIOLETA (no se imprime / not printed)"; const string CAPA_01="FONDO VIOLETA (no se imprime)"; // la segunda es de la version 0.1
  static bool EsVioleta(dynamic c){ string n=(string)c.Name; return n==CAPA||n==CAPA_01; }
  public dynamic App;
  const int cdrMillimeter=3,cdrInch=1,cdrPNG=802,cdrSelection=2,cdrRGB=4,cdrBitmap=5,cdrGroup=7;
  public static object Item(object col,int i){ return col.GetType().InvokeMember("Item",BindingFlags.InvokeMethod|BindingFlags.GetProperty,null,col,new object[]{i}); }
  static void Probar(Action a){ try{a();}catch(Exception e){ Registro.Anotar("opcional: "+e.Message); } }
  public bool Vivo(){ if(App==null)return false; try{ Convert.ToString(App.Version); return true; }catch{ App=null; return false; } }
  public void Conectar(){
    if(Vivo())return; var pr=Process.GetProcessesByName("CorelDRW"); 
    if(pr.Length==0) throw new AvisoException("Primero abrí CorelDRAW y después volvé a tocar el botón.");
    var ids=new List<string>(); try{ ids.Add("CorelDRAW.Application."+pr[0].MainModule.FileVersionInfo.FileMajorPart); }catch(Exception e){Registro.Anotar(e.Message);} 
    ids.Add("CorelDRAW.Application"); for(int v=28;v>=17;v--) ids.Add("CorelDRAW.Application."+v);
    foreach(var id in ids.Distinct()){ 
      try{ App=System.Runtime.InteropServices.Marshal.GetActiveObject(id); Registro.Anotar("conectado a "+id); return; }catch{}
      try{ var t=Type.GetTypeFromProgID(id); if(t==null)continue; App=Activator.CreateInstance(t); if(App!=null){ Probar(()=>{App.Visible=true;}); Registro.Anotar("conectado (nuevo) a "+id); return; } }catch(Exception e){Registro.Anotar(id+": "+e.Message);} }
    throw new AvisoException("CorelDRAW está abierto pero no deja conectarse.\n\nSi lo abriste \"como administrador\", cerralo y abrilo normal. Si sigue igual, pasame el registro (botón de abajo a la izquierda)."); }
  dynamic Doc(){ Conectar(); if((int)App.Documents.Count==0) throw new AvisoException("No hay ningún archivo abierto en CorelDRAW.\n\nCreá una plancha nueva en el paso 1 o abrí un archivo."); return App.ActiveDocument; }
  T EnMm<T>(string nombre,dynamic doc,Func<T> f){
    object u=doc.Unit; doc.Unit=cdrInch; double p=(double)doc.ActivePage.SizeWidth; doc.Unit=cdrMillimeter; double m=(double)doc.ActivePage.SizeWidth;
    if(Math.Abs(m/p-25.4)>.05){ doc.Unit=(dynamic)u; throw new Exception(L.T("Esta versión de Corel mide distinto (relación {0}).",m/p)); }
    bool grupo=nombre!="exportar"&&nombre!="traer imagen"&&nombre!="revisar"; if(grupo) doc.BeginCommandGroup("Violeta: "+L.T(nombre)); try{ return f(); } finally{ if(grupo) Probar(()=>doc.EndCommandGroup()); Probar(()=>{doc.Unit=(dynamic)u;}); Probar(()=>App.ActiveWindow.Refresh()); } }
  public string Estado(){ try{ if(App==null)return L.T("Corel: sin conectar"); return L.T("Corel: conectado")+((int)App.Documents.Count>0?" · "+App.ActiveDocument.Name:L.T(" · sin archivo abierto")); }catch{ App=null; return L.T("Corel: sin conectar"); } }

  // ---- 1. Plancha ----
  public void NuevaPlancha(double anchoCm,double largoCm){ Conectar(); dynamic d=App.CreateDocument(); EnMm<bool>("nueva plancha",d,(Func<bool>)(()=>{ d.ActivePage.SetSize(anchoCm*10,largoCm*10); PonerVioleta(d.ActivePage); return true; })); Probar(()=>App.ActiveWindow.ActiveView.ToFitPage()); }
  public void AgregarVioleta(){ var d=Doc(); EnMm<bool>("fondo violeta",d,(Func<bool>)(()=>{ PonerVioleta(d.ActivePage); return true; })); }
  static List<dynamic> Capas(dynamic pag){ var l=new List<dynamic>(); int n=(int)pag.Layers.Count; for(int i=1;i<=n;i++) l.Add(Item((object)pag.Layers,i)); return l; }
  static dynamic BuscarVioleta(dynamic pag){ foreach(dynamic c in Capas(pag)) if(EsVioleta(c)) return c; return null; }
  static bool Especial(dynamic c){ try{ return (bool)c.IsSpecialLayer; }catch{ return false; } }
  static dynamic CapaDeTrabajo(dynamic pag){ foreach(dynamic c in Capas(pag)) if(!EsVioleta(c)&&!Especial(c)){ bool e=true; try{e=(bool)c.Editable&&(bool)c.Visible;}catch{} if(e) return c; }
    dynamic n=pag.CreateLayer(L.T("Diseños")); return n; }
  static void PonerVioleta(dynamic pag){
    dynamic trabajo=CapaDeTrabajo(pag); dynamic c=BuscarVioleta(pag); if(c==null){ c=pag.CreateLayer(CAPA); } 
    c.Visible=true; c.Editable=true; Vaciar(c);
    dynamic r=c.CreateRectangle2((double)pag.LeftX,(double)pag.BottomY,(double)pag.SizeWidth,(double)pag.SizeHeight); r.Fill.UniformColor.RGBAssign(150,60,255); Probar(()=>r.Outline.SetNoOutline());
    List<dynamic> cs=Capas(pag); dynamic ult=null; foreach(dynamic k in cs) if(!EsVioleta(k)&&!Especial(k)) ult=k; if(ult!=null){ dynamic u=ult; Probar(()=>c.MoveBelow(u)); }
    c.Printable=false; c.Editable=false; Probar(()=>trabajo.Activate()); }
  static void Vaciar(dynamic c){ for(int i=(int)c.Shapes.Count;i>=1;i--){ dynamic s=Item((object)c.Shapes,i); s.Delete(); } }

  // ---- 2. Imagen ----
  static List<dynamic> Lista(dynamic col){ var l=new List<dynamic>(); int n=(int)col.Count; for(int i=1;i<=n;i++) l.Add(Item((object)col,i)); return l; }
  public ImagenDeCorel TraerSeleccion(){ var d=Doc(); return EnMm<ImagenDeCorel>("traer imagen",d,(Func<ImagenDeCorel>)(()=>{
    dynamic sel=App.ActiveSelectionRange; if((int)sel.Count==0) throw new AvisoException("Primero seleccioná en Corel la imagen que querés preparar (un clic sobre ella) y volvé a tocar el botón.");
    double x=1e18,y=1e18,x2=-1e18,y2=-1e18; double dpi=300; foreach(dynamic s in Lista(sel)){ x=Math.Min(x,(double)s.LeftX);x2=Math.Max(x2,(double)s.RightX);y=Math.Min(y,(double)s.BottomY);y2=Math.Max(y2,(double)s.TopY);
      if((int)s.Type==cdrBitmap){ dynamic q=s; Probar(()=>{ dpi=Math.Max(dpi,Math.Min(600,(double)q.Bitmap.ResolutionX)); }); } }
    double w=x2-x,h=y2-y; if(w/25.4*dpi*h/25.4*dpi>100e6) throw new AvisoException("Lo que seleccionaste es demasiado grande para procesarlo junto. Elegí un diseño solo.");
    string f=Path.Combine(Path.GetTempPath(),"dtf_"+Guid.NewGuid().ToString("N")+".png");
    dynamic ex=d.ExportBitmap(f,cdrPNG,cdrSelection,cdrRGB,(int)Math.Round(w/25.4*dpi),(int)Math.Round(h/25.4*dpi),(int)dpi,(int)dpi,1,false,true); if(ex!=null) ex.Finish();
    if(!File.Exists(f)) throw new Exception(L.T("Corel no entregó la imagen (no se creó el PNG).")); var im=Img.Abrir(f); im.Dpi=im.W/(w/25.4); Probar(()=>File.Delete(f));
    return new ImagenDeCorel{Imagen=im,X=x,Y=y,W=w,H=h,Original=(object)sel}; })); }
  public void MandarImagen(Img m,ImagenDeCorel de,bool reemplazar){ var d=Doc();
    string dir=Path.Combine(Path.GetTempPath(),"Violeta"); Directory.CreateDirectory(dir); string f=Path.Combine(dir,"diseno_"+DateTime.Now.ToString("HHmmss")+".png"); m.GuardarPng(f);
    EnMm<bool>("imagen preparada",d,(Func<bool>)(()=>{ dynamic pag=d.ActivePage; dynamic capa=CapaDeTrabajo(pag); capa.Activate(); capa.Import(f);
      dynamic s=App.ActiveSelectionRange; if((int)s.Count==0) throw new Exception(L.T("Corel no importó la imagen.")); dynamic sh=Item((object)s,1);
      if(de!=null){ sh.SetSize(de.W,de.H); sh.Move(de.X-(double)sh.LeftX,de.Y-(double)sh.BottomY); if(reemplazar) Probar(()=>((dynamic)de.Original).Delete()); }
      else { sh.SetSize(m.W/m.Dpi*25.4,m.H/m.Dpi*25.4); sh.Move((double)pag.CenterX-((double)sh.LeftX+(double)sh.RightX)/2,(double)pag.CenterY-((double)sh.BottomY+(double)sh.TopY)/2); } return true; })); }

  // ---- 3. Vectorizar ----
  public void Vectorizar(int tipo,int detalle,int colores,bool sacarFondo){ var d=Doc(); EnMm<bool>("vectorizar",d,(Func<bool>)(()=>{
    dynamic sel=App.ActiveSelectionRange; if((int)sel.Count!=1||(int)((dynamic)Item((object)sel,1)).Type!=cdrBitmap) throw new AvisoException("Seleccioná en Corel UNA sola imagen (foto, JPG o PNG) y volvé a tocar el botón.");
    dynamic s=Item((object)sel,1); dynamic t=s.Bitmap.Trace(tipo); t.DetailLevelPercent=detalle; t.DeleteOriginalObject=false; t.RemoveBackground=sacarFondo; t.RemoveEntireBackColor=false; if(colores>0) Probar(()=>t.SetColorCount(colores)); t.Finish(); return true; })); }

  // ---- 4. Acomodar ----
  public string Acomodar(bool todo,int copias,double sepMm,double margenMm,bool girar,bool ajustarLargo){ var d=Doc(); return EnMm<string>("acomodar",d,(Func<string>)(()=>{
    dynamic pag=d.ActivePage; var its=new List<dynamic>();
    if(todo){ foreach(dynamic c in Capas(pag)) if(!EsVioleta(c)&&!Especial(c)) foreach(dynamic s in Lista(c.Shapes)) its.Add(s); } else foreach(dynamic s in Lista(App.ActiveSelectionRange)) its.Add(s);
    if(its.Count==0) throw todo?new AvisoException("La plancha está vacía."):new AvisoException("Primero seleccioná en Corel los diseños que querés acomodar.\n\nSi un diseño tiene varias partes, agrupalo antes con Ctrl+G.");
    if(its.Count*copias>1500) throw new AvisoException("Son demasiadas piezas sueltas ({0}). Agrupá cada diseño con Ctrl+G y probá otra vez.",its.Count*copias);
    var ps=new List<Pieza>(); foreach(dynamic s in its) for(int k=0;k<copias;k++) ps.Add(new Pieza{W=(double)s.SizeWidth,H=(double)s.SizeHeight,Id=ps.Count});
    double util=(double)pag.SizeWidth-2*margenMm; double largo=Acomodo.Calcular(ps,util,sepMm,girar);
    var obj=new List<dynamic>(); foreach(dynamic s in its){ obj.Add(s); for(int k=1;k<copias;k++) obj.Add(s.Duplicate(0.0,0.0)); }
    double nec=largo+2*margenMm; bool entra=nec<=(double)pag.SizeHeight+.01; if(ajustarLargo){ pag.SetSize((double)pag.SizeWidth,Math.Ceiling(nec/10)*10); }
    double izq=(double)pag.LeftX+margenMm,arr=(double)pag.TopY-margenMm;
    foreach(var p in ps){ dynamic s=obj[p.Id]; if(p.Girada) s.Rotate(90.0); s.Move(izq+p.X-(double)s.LeftX,arr-p.Y-(double)s.TopY); }
    if(BuscarVioleta(pag)!=null) PonerVioleta(pag);
    return L.T("Listo: {0} piezas en {1:0.#} × {2:0.#} cm.",ps.Count,(double)pag.SizeWidth/10,nec/10)+(entra||ajustarLargo?"":L.T("\n\nOJO: no entra todo en el largo de la página. Marcá \"Ajustar el largo\" o sacá copias.")); })); }

  // ---- 5. Revisar y exportar ----
  void Bitmaps(dynamic s,List<dynamic> l){ int t=(int)s.Type; if(t==cdrBitmap) l.Add(s); if(t==cdrGroup) foreach(dynamic k in Lista(s.Shapes)) Bitmaps(k,l); 
    dynamic pc=null; try{ pc=s.PowerClip; }catch{} if(pc!=null) try{ foreach(dynamic k in Lista(pc.Shapes)) Bitmaps(k,l); }catch{} }
  public List<string> RevisarPlancha(int minDpi){ var d=Doc(); return EnMm<List<string>>("revisar",d,(Func<List<string>>)(()=>{ var r=new List<string>(); dynamic pag=d.ActivePage; double x=(double)pag.LeftX,x2=(double)pag.RightX,y=(double)pag.BottomY,y2=(double)pag.TopY; int n=0,fuera=0,opacas=0,pocos=0; double peor=1e9; 
    foreach(dynamic c in Capas(pag)){ if(EsVioleta(c)||Especial(c))continue; foreach(dynamic s in Lista(c.Shapes)){ n++; if((double)s.LeftX<x-.5||(double)s.RightX>x2+.5||(double)s.BottomY<y-.5||(double)s.TopY>y2+.5)fuera++;
      var bs=new List<dynamic>(); Bitmaps(s,bs); foreach(dynamic b in bs){ dynamic q=b; Probar(()=>{ double dp=(double)q.Bitmap.ResolutionX; if(dp<minDpi){pocos++;peor=Math.Min(peor,dp);} if(!(bool)q.Bitmap.Transparent)opacas++; }); } } }
    if(n==0){ r.Add("✖ "+L.T("La plancha está vacía.")); return r; } r.Add(L.T("✔ {0} diseños en {1:0.#} × {2:0.#} cm.",n,(x2-x)/10,(y2-y)/10));
    if(fuera>0) r.Add(L.T("✖ {0} se salen de la página: esa parte se corta.",fuera)); 
    if(opacas>0) r.Add(L.T("⚠ {0} imágenes no tienen transparencia: salen con su fondo, como rectángulo. Si no querías eso, pasalas por el paso 2.",opacas));
    if(pocos>0) r.Add(L.T("⚠ {0} imágenes tienen menos de {1} dpi (la peor, {2:0}): pueden salir borrosas.",pocos,minDpi,peor));
    if(fuera+opacas+pocos==0) r.Add(L.T("✔ No encontré problemas.")); return r; })); }
  public InformePdf ExportarPdf(string ruta,bool cmyk){ var d=Doc(); EnMm<bool>("exportar",d,(Func<bool>)(()=>{ dynamic pag=d.ActivePage; dynamic v=BuscarVioleta(pag); if(v!=null){ v.Editable=true; Vaciar(v); }
    try{ dynamic s=d.PDFSettings; Probar(()=>s.Reset()); s.pdfVersion=9; // 9 = PDF 1.7 (Acrobat 9)
      s.ColorMode=cmyk?1:0; s.PublishRange=1; Probar(()=>{s.BitmapCompression=3;}); Probar(()=>{s.DownsampleColor=false;s.DownsampleGray=false;s.DownsampleMono=false;}); Probar(()=>{s.TextAsCurves=true;}); Probar(()=>{s.ComplexFillsAsBitmaps=false;});
      Probar(()=>{s.IncludeBleed=false;}); Probar(()=>{s.CropMarks=false;s.RegistrationMarks=false;s.DensitometerScales=false;s.FileInformation=false;}); 
      if(File.Exists(ruta)) File.Delete(ruta); d.PublishToPDF(ruta); } finally{ if(v!=null) PonerVioleta(pag); } return true; }));
    if(!File.Exists(ruta)) throw new Exception(L.T("Corel no creó el PDF.")); return RevisorPdf.Revisar(ruta); }
}
public static class Registro { public static string Ruta{get{ string d=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Violeta"); Directory.CreateDirectory(d); return Path.Combine(d,"registro.txt"); }}
  public static void Anotar(string s){ try{ File.AppendAllText(Ruta,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ")+s+Environment.NewLine);}catch{} } }
}
