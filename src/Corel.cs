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
  /// Prueba varias formas de pedir lo mismo: Corel rechaza algunas si falta un dato opcional.
  static object Intentar(string que,params Func<object>[] formas){ Exception ult=null; for(int i=0;i<formas.Length;i++) try{ var r=formas[i](); if(i>0) Registro.Anotar(que+": funcionó la forma "+(i+1)); return r; }catch(Exception e){ ult=e; Registro.Anotar(que+", forma "+(i+1)+": "+e.Message); }
    throw new Exception(que+": "+ult.Message,ult); }
  // ---- linea de corte ----
  public const string CORTE="CORTE / CUT";
  static void EstiloCorte(dynamic c){ dynamic o=c.Outline; Probar(()=>{o.Type=1;}); o.Width=0.0762; o.Color.RGBAssign(255,0,255); }
  dynamic PonerCorte(dynamic d,dynamic capa,dynamic sh,Contorno k,string nombre){ double esc=(double)sh.SizeWidth/k.AnchoMm,x0=(double)sh.LeftX,y0=(double)sh.TopY; Func<Pt,Pt> f=p=>new Pt(x0+p.X*esc,y0-p.Y*esc);
    dynamic crv=App.CreateCurve(d); foreach(var t in k.Trazos){ var i=f(t.Inicio); dynamic sp=crv.CreateSubPath(i.X,i.Y); foreach(var c in t.Curvas){ Pt a=f(c[0]),b=f(c[1]),e=f(c[2]); sp.AppendCurveSegment2(e.X,e.Y,a.X,a.Y,b.X,b.Y,false); } sp.Closed=true; }
    dynamic co=capa.CreateCurve(crv); co.Name=CORTE; Probar(()=>co.Fill.ApplyNoFill()); EstiloCorte(co);
    Func<object> elegir=()=>{ sh.CreateSelection(); co.AddToSelection(); return null; };
    dynamic g=Intentar("agrupar",()=>{ elegir(); return (object)App.ActiveSelection.Group(); },()=>{ elegir(); return (object)App.ActiveSelectionRange.Group(); },()=>{ dynamic r=App.CreateShapeRange(); r.Add(sh); r.Add(co); return (object)r.Group(); }); Probar(()=>{g.Name=(nombre??"diseno")+" + "+CORTE;}); return g; }
  static void JuntarCortes(dynamic s,List<dynamic> l){ string n=null; try{ n=(string)s.Name; }catch{} int t=(int)s.Type; if(t!=cdrGroup){ if(n==CORTE) l.Add(s); return; } foreach(dynamic k in Lista(s.Shapes)) JuntarCortes(k,l); }
  static List<dynamic> Cortes(dynamic pag){ var l=new List<dynamic>(); foreach(dynamic c in Capas(pag)) if(!EsVioleta(c)&&!Especial(c)) foreach(dynamic s in Lista(c.Shapes)) JuntarCortes(s,l); return l; }
  public int ContarCortes(){ return Cortes(Doc().ActivePage).Count; }
  static object Nada{get{ return new System.Runtime.InteropServices.DispatchWrapper(null); }}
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
    ExportarSeleccion(d,f,(int)Math.Round(w/25.4*dpi),(int)Math.Round(h/25.4*dpi),(int)dpi); var im=Img.Abrir(f); im.Dpi=im.W/(w/25.4); Probar(()=>File.Delete(f));
    return new ImagenDeCorel{Imagen=im,X=x,Y=y,W=w,H=h,Original=(object)sel}; })); }
  dynamic Importar(dynamic capa,string f){ int antes=(int)capa.Shapes.Count; Func<bool> entro=()=>(int)capa.Shapes.Count>antes;
    Func<Action,Func<object>> forma=a=>()=>{ if(entro())return null; try{a();}catch{ if(!entro())throw; } if(!entro()) throw new Exception(L.T("Corel no importó la imagen.")); return null; };
    Intentar("importar",forma(()=>{ dynamic o=App.CreateStructImportOptions(); dynamic i=capa.ImportEx(f,cdrPNG,o); i.Finish(); }),forma(()=>{ dynamic o=App.CreateStructImportOptions(); capa.Import(f,cdrPNG,o); }),
      forma(()=>{ dynamic i=capa.ImportEx(f,cdrPNG,(dynamic)Nada); i.Finish(); }),forma(()=>capa.Import(f,cdrPNG,(dynamic)Nada)),forma(()=>capa.Import(f,cdrPNG)),forma(()=>capa.Import(f)));
    dynamic sel=App.ActiveSelectionRange; return (int)sel.Count==1?Item((object)sel,1):Item((object)capa.Shapes,1); }
  void ExportarSeleccion(dynamic d,string f,int px,int py,int dpi){ Action<object> fin=x=>{ if(x!=null)((dynamic)x).Finish(); if(!File.Exists(f)) throw new Exception(L.T("Corel no entregó la imagen (no se creó el PNG).")); };
    Intentar("traer imagen",()=>{ fin((object)d.ExportBitmap(f,cdrPNG,cdrSelection,cdrRGB,px,py,dpi,dpi,1,false,true)); return null; },
      ()=>{ dynamic o=App.CreateStructExportOptions(); o.ImageType=cdrRGB; o.SizeX=px; o.SizeY=py; o.ResolutionX=dpi; o.ResolutionY=dpi; o.AntiAliasingType=1; o.Transparent=true; o.Dithered=false; dynamic p=App.CreateStructPaletteOptions(); fin((object)d.ExportEx(f,cdrPNG,cdrSelection,o,p)); return null; },
      ()=>{ fin((object)d.ExportBitmap(f,cdrPNG,cdrSelection,cdrRGB,px,py,dpi,dpi,1,false,true,true,false,0,(dynamic)Nada,(dynamic)Nada)); return null; }); }
  public object MandarImagen(Img m,ImagenDeCorel de,bool reemplazar,string nombre=null,Contorno corte=null,double lpi=0){ var d=Doc(); double fw=m.W/m.Dpi*25.4,fh=m.H/m.Dpi*25.4; if(de!=null&&Math.Abs(fw-de.W)<.3){ fw=de.W; fh=de.H; }
    string dir=Path.Combine(Path.GetTempPath(),"Violeta"); Directory.CreateDirectory(dir); string f=Path.Combine(dir,"diseno_"+Guid.NewGuid().ToString("N").Substring(0,12)+".png"); m.GuardarPng(f);
    return EnMm<object>("imagen preparada",d,(Func<object>)(()=>{ dynamic pag=d.ActivePage; dynamic capa=CapaDeTrabajo(pag); capa.Activate(); dynamic sh=Importar(capa,f); if(nombre!=null||lpi>0) Probar(()=>{sh.Name=(nombre??"diseno")+(lpi>0?MarcaTrama(lpi,fw,fh):"");});
      if(de!=null){ sh.SetSize(fw,fh); sh.Move(de.X+(de.W-fw)/2-(double)sh.LeftX,de.Y+(de.H-fh)/2-(double)sh.BottomY); if(reemplazar) Probar(()=>((dynamic)de.Original).Delete()); }
      else { sh.SetSize(fw,fh); sh.Move((double)pag.CenterX-((double)sh.LeftX+(double)sh.RightX)/2,(double)pag.CenterY-((double)sh.BottomY+(double)sh.TopY)/2); } Probar(()=>File.Delete(f)); if(corte!=null&&corte.Trazos.Count>0) sh=PonerCorte(d,capa,sh,corte,nombre); return (object)sh; })); }
  // La medida con que se hicieron los puntos viaja en el nombre del objeto: si despues lo agrandan, se nota.
  static string MarcaTrama(double lpi,double w,double h){ return string.Format(System.Globalization.CultureInfo.InvariantCulture," · semitono {0:0} lpi · {1:0.0}x{2:0.0} mm",lpi,w,h); }
  static void TramasCambiadas(dynamic s,List<double[]> mal){ string n=null; try{ n=(string)s.Name; }catch{} var m=System.Text.RegularExpressions.Regex.Match(n??"",@"semitono (\d+) lpi · ([\d.]+)x([\d.]+) mm");
    if(m.Success){ var c=System.Globalization.CultureInfo.InvariantCulture; double w=double.Parse(m.Groups[2].Value,c),h=double.Parse(m.Groups[3].Value,c),a=(double)s.SizeWidth,b=(double)s.SizeHeight,ang=0; try{ ang=(double)s.RotationAngle; }catch{}
      if(Math.Abs(ang/90-Math.Round(ang/90))<.01){ Func<double,double,bool> igual=(x,y)=>Math.Abs(x-y)<=Math.Max(.4,y*.01); if(!(igual(a,w)&&igual(b,h))&&!(igual(a,h)&&igual(b,w))){ double lpi=double.Parse(m.Groups[1].Value,c); mal.Add(new[]{lpi,lpi*Math.Max(w,h)/Math.Max(a,b)}); } } return; }
    if((int)s.Type==cdrGroup) foreach(dynamic k in Lista(s.Shapes)) TramasCambiadas(k,mal); }
  /// Hasta donde llega lo que ya hay en la hoja (null si esta vacia).
  public double? FondoOcupado(){ var d=Doc(); return EnMm<double?>("revisar",d,(Func<double?>)(()=>{ dynamic pag=d.ActivePage; double? r=null; double x=(double)pag.LeftX,x2=(double)pag.RightX; foreach(dynamic c in Capas(pag)) if(!EsVioleta(c)&&!Especial(c)) foreach(dynamic s in Lista(c.Shapes)) if((double)s.RightX>x&&(double)s.LeftX<x2){ double b=(double)s.BottomY; if(r==null||b<r) r=b; } return r; })); }
  /// Ubica las recien llegadas debajo de lo que habia, sin moverlo. Devuelve si entraron en la hoja.
  public bool Ubicar(List<object> nuevas,double? fondo){ var d=Doc(); return EnMm<bool>("acomodar",d,(Func<bool>)(()=>{ dynamic pag=d.ActivePage; var ps=new List<Pieza>(); double an=(double)pag.SizeWidth-10; foreach(dynamic s in nuevas){ ps.Add(new Pieza{W=(double)s.SizeWidth,H=(double)s.SizeHeight,Id=ps.Count}); an=Math.Max(an,(double)s.SizeWidth); }
    double largo=Acomodo.Calcular(ps,an,10,false),arr=(double)pag.TopY-5; if(fondo.HasValue) arr=Math.Min(arr,fondo.Value-10); foreach(var p in ps){ dynamic s=nuevas[p.Id]; s.Move((double)pag.LeftX+5+p.X-(double)s.LeftX,arr-p.Y-(double)s.TopY); } return arr-largo>=(double)pag.BottomY-.01&&an<=(double)pag.SizeWidth; })); }

  // ---- 3. Vectorizar ----
  public void Vectorizar(int tipo,int detalle,int colores,bool sacarFondo){ var d=Doc(); EnMm<bool>("vectorizar",d,(Func<bool>)(()=>{
    dynamic sel=App.ActiveSelectionRange; if((int)sel.Count!=1||(int)((dynamic)Item((object)sel,1)).Type!=cdrBitmap) throw new AvisoException("Seleccioná en Corel UNA sola imagen (foto, JPG o PNG) y volvé a tocar el botón.");
    dynamic s=Item((object)sel,1); dynamic t=Intentar("vectorizar",()=>(object)s.Bitmap.Trace(tipo),()=>(object)s.Bitmap.Trace(tipo,25,detalle),()=>(object)s.Bitmap.Trace(tipo,25,detalle,5,0,colores,false,sacarFondo,false)); t.DetailLevelPercent=detalle; t.DeleteOriginalObject=false; t.RemoveBackground=sacarFondo; t.RemoveEntireBackColor=false; if(colores>0) Probar(()=>t.SetColorCount(colores)); t.Finish(); return true; })); }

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
  /// Recorre todos los pasos en un documento nuevo y dice cual anda y cual no.
  public List<string> Autoprueba(string pdf){ Conectar(); var r=new List<string>(); int mal=0; 
    Action<string,Func<string>> paso=(n,f)=>{ string e; try{ e=f(); }catch(Exception x){ while(x is TargetInvocationException&&x.InnerException!=null)x=x.InnerException; e=x.Message; Registro.Anotar("prueba "+n+": "+x); } if(e!=null)mal++; string l=(e==null?"✔ ":"✖ ")+L.T(n)+(e==null?"":": "+e); r.Add(l); Registro.Anotar("prueba "+l); };
    Registro.Anotar("--- prueba completa, Corel "+Convert.ToString(App.Version)+", Violeta "+Assembly.GetExecutingAssembly().GetName().Version);
    var im=new Img(600,400); for(int y=0;y<400;y++)for(int x=0;x<600;x++){ double a=(x-300)/290.0,b=(y-200)/190.0,q=a*a+b*b; im.P[y*600+x]=q>1?0:q>.6?unchecked((int)0xFF00CC44):unchecked((int)0xFF101010); } im.Dpi=300;
    Func<dynamic> capa=()=>CapaDeTrabajo(App.ActiveDocument.ActivePage); Func<Func<string>,string> mm=f=>{ dynamic d=App.ActiveDocument; return EnMm<string>("revisar",d,f); };
    paso("Crear la plancha violeta",()=>{ NuevaPlancha(57,100); return BuscarVioleta(App.ActiveDocument.ActivePage)==null?"-":null; });
    paso("Mandar una imagen a Corel",()=>{ MandarImagen(im,null,false); return mm(()=>{ dynamic s=Item((object)capa().Shapes,1); double w=(double)s.SizeWidth; return Math.Abs(w-50.8)>.5?L.T("quedó de {0:0.0} mm y tenía que ser de {1:0.0}",w,50.8):null; }); });
    paso("Traer una imagen de Corel",()=>{ dynamic s=Item((object)capa().Shapes,1); s.CreateSelection(); var t=TraerSeleccion(); int k=t.Imagen.P[0]; if((uint)k>>24>10) return L.T("llegó sin transparencia"); return Math.Abs(t.W-50.8)>.5?L.T("quedó de {0:0.0} mm y tenía que ser de {1:0.0}",t.W,50.8):null; });
    paso("Reemplazar la original",()=>{ double x0=0; mm(()=>{ x0=(double)((dynamic)Item((object)capa().Shapes,1)).LeftX; return null; }); dynamic s=Item((object)capa().Shapes,1); s.CreateSelection(); var t=TraerSeleccion(); MandarImagen(t.Imagen,t,true); return mm(()=>{ if((int)capa().Shapes.Count!=1) return L.T("quedaron {0} en vez de {1}",(int)capa().Shapes.Count,1); double x1=(double)((dynamic)Item((object)capa().Shapes,1)).LeftX; return Math.Abs(x1-x0)>.5?L.T("quedó corrida {0:0.0} mm",x1-x0):null; }); });
    paso("Repetir y acomodar",()=>{ dynamic s=Item((object)capa().Shapes,1); s.CreateSelection(); Acomodar(false,12,10,5,true,true); int n=(int)capa().Shapes.Count; return n!=12?L.T("quedaron {0} en vez de {1}",n,12):null; });
    paso("Vectorizar",()=>{ int n=(int)capa().Shapes.Count; dynamic s=Item((object)capa().Shapes,1); s.CreateSelection(); Vectorizar(2,60,0,true); return (int)capa().Shapes.Count<=n?L.T("no apareció el vector"):null; });
    paso("Línea de corte",()=>{ var k=Contorno.De(im,new Ajustes{Corte=true,CorteSep=2}); MandarImagen(im,null,false,"prueba",k); string e=mm(()=>{ List<dynamic> l=Cortes(App.ActiveDocument.ActivePage); if(l.Count!=1) return L.T("quedaron {0} en vez de {1}",l.Count,1); double w=(double)l[0].SizeWidth,q=580/300.0*25.4+4; return Math.Abs(w-q)>.6?L.T("quedó de {0:0.0} mm y tenía que ser de {1:0.0}",w,q):null; }); if(e!=null) return e;
      dynamic s=Item((object)capa().Shapes,1); s.CreateSelection(); Acomodar(false,3,10,5,true,false); int n=ContarCortes(); if(n!=3) return L.T("quedaron {0} en vez de {1}",n,3); Acomodar(true,1,10,5,true,true); return null; });
    paso("Revisar la plancha",()=>{ var l=RevisarPlancha(150); foreach(var x in l) Registro.Anotar("   "+x); return l.Count==0?"-":null; });
    paso("Exportar el PDF",()=>{ string c; int n; CrearPdf(pdf,false,0,out c,out n); if(n>0&&(c==null||!File.Exists(c))) return L.T("no salió el PDF de corte"); var i=RevisorPdf.Revisar(pdf); return i.Mal?"PDF "+i.Version+" "+i.NormaX+" · "+i.ConRecuadroBlanco:null; });
    r.Insert(0,mal==0?L.T("Todo funcionó."):L.T("Fallaron {0} de {1} pasos.",mal,r.Count)); return r; }
  void Bitmaps(dynamic s,List<dynamic> l){ int t=(int)s.Type; if(t==cdrBitmap) l.Add(s); if(t==cdrGroup) foreach(dynamic k in Lista(s.Shapes)) Bitmaps(k,l); 
    dynamic pc=null; try{ pc=s.PowerClip; }catch{} if(pc!=null) try{ foreach(dynamic k in Lista(pc.Shapes)) Bitmaps(k,l); }catch{} }
  public List<string> RevisarPlancha(int minDpi){ var d=Doc(); return EnMm<List<string>>("revisar",d,(Func<List<string>>)(()=>{ var r=new List<string>(); dynamic pag=d.ActivePage; double x=(double)pag.LeftX,x2=(double)pag.RightX,y=(double)pag.BottomY,y2=(double)pag.TopY; int n=0,fuera=0,opacas=0,pocos=0; double peor=1e9; 
    foreach(dynamic c in Capas(pag)){ if(EsVioleta(c)||Especial(c))continue; foreach(dynamic s in Lista(c.Shapes)){ n++; if((double)s.LeftX<x-.5||(double)s.RightX>x2+.5||(double)s.BottomY<y-.5||(double)s.TopY>y2+.5)fuera++;
      var bs=new List<dynamic>(); Bitmaps(s,bs); foreach(dynamic b in bs){ dynamic q=b; Probar(()=>{ double dp=(double)q.Bitmap.ResolutionX; if(dp<minDpi){pocos++;peor=Math.Min(peor,dp);} if(!(bool)q.Bitmap.Transparent)opacas++; }); } } }
    if(n==0){ r.Add("✖ "+L.T("La plancha está vacía.")); return r; } r.Add(L.T("✔ {0} diseños en {1:0.#} × {2:0.#} cm.",n,(x2-x)/10,(y2-y)/10));
    var tr=new List<double[]>(); foreach(dynamic c in Capas(pag)) if(!EsVioleta(c)&&!Especial(c)) foreach(dynamic s in Lista(c.Shapes)) TramasCambiadas(s,tr); if(tr.Count>0) r.Add(L.T("⚠ {0} diseños con semitonos cambiaron de tamaño en Corel: el punto era de {1:0} lpi y ahora es de unos {2:0}. Volvé a mandarlos con la medida nueva.",tr.Count,tr[0][0],tr[0][1]));
    int nc=Cortes(pag).Count; if(nc>0) r.Add(L.T("✂ {0} contornos de corte.",nc));
    if(fuera>0) r.Add(L.T("✖ {0} se salen de la página: esa parte se corta.",fuera)); 
    if(opacas>0) r.Add(L.T("⚠ {0} imágenes no tienen transparencia: salen con su fondo, como rectángulo. Si no querías eso, pasalas por el paso 2.",opacas));
    if(pocos>0) r.Add(L.T("⚠ {0} imágenes tienen menos de {1} dpi (la peor, {2:0}): pueden salir borrosas.",pocos,minDpi,peor));
    if(fuera+opacas+pocos+tr.Count==0) r.Add(L.T("✔ No encontré problemas.")); return r; })); }
  public InformePdf ExportarPdf(string ruta,bool cmyk){ string c; int n; CrearPdf(ruta,cmyk,0,out c,out n); return RevisorPdf.Revisar(ruta); }
  /// corte: 0 = en un PDF aparte, 1 = en el mismo PDF, 2 = no sale. Devuelve el archivo de corte (o null) y cuantos contornos hay.
  public void CrearPdf(string ruta,bool cmyk,int corte,out string rutaCorte,out int cuantos){ var d=Doc(); string rc=null; int n=0; EnMm<bool>("exportar",d,(Func<bool>)(()=>{ dynamic pag=d.ActivePage; List<dynamic> cs=Cortes(pag); n=cs.Count; dynamic v=BuscarVioleta(pag); if(v!=null){ v.Editable=true; Vaciar(v); }
    try{ bool tapar=corte!=1&&n>0; try{ if(tapar) foreach(dynamic c in cs) c.Outline.SetNoOutline(); Publicar(d,ruta,cmyk); } finally{ if(tapar) foreach(dynamic c in cs) EstiloCorte(c); }
      if(corte==0&&n>0){ string f=Path.Combine(Path.GetDirectoryName(ruta),Path.GetFileNameWithoutExtension(ruta)+L.T("_corte")+".pdf"); PublicarCorte(d,pag,cs,f); rc=f; } } finally{ if(v!=null) PonerVioleta(pag); } return true; })); rutaCorte=rc; cuantos=n; }
  /// Copia solo los contornos a una capa temporal y apaga las demas mientras exporta.
  static void PublicarCorte(dynamic d,dynamic pag,List<dynamic> cs,string f){ var antes=new List<KeyValuePair<object,bool>>(); foreach(dynamic c in Capas(pag)) if(!Especial(c)) antes.Add(new KeyValuePair<object,bool>((object)c,(bool)c.Printable)); dynamic t=pag.CreateLayer("Violeta temporal");
    try{ foreach(dynamic c in cs) EstiloCorte(t.CreateCurve(c.Curve)); foreach(var a in antes) ((dynamic)a.Key).Printable=false; Publicar(d,f,false); } finally{ foreach(var a in antes){ var z=a; Probar(()=>{((dynamic)z.Key).Printable=z.Value;}); } t.Delete(); } }
  static void Publicar(dynamic d,string ruta,bool cmyk){ dynamic s=d.PDFSettings; Probar(()=>s.Reset()); s.pdfVersion=9; // 9 = PDF 1.7 (Acrobat 9)
    s.ColorMode=cmyk?1:0; s.PublishRange=1; Probar(()=>{s.BitmapCompression=3;}); Probar(()=>{s.DownsampleColor=false;s.DownsampleGray=false;s.DownsampleMono=false;}); Probar(()=>{s.TextAsCurves=true;}); Probar(()=>{s.ComplexFillsAsBitmaps=false;});
    Probar(()=>{s.IncludeBleed=false;}); Probar(()=>{s.CropMarks=false;s.RegistrationMarks=false;s.DensitometerScales=false;s.FileInformation=false;});
    if(File.Exists(ruta)) File.Delete(ruta); d.PublishToPDF(ruta); if(!File.Exists(ruta)) throw new Exception(L.T("Corel no creó el PDF.")); }
}
public static class Registro { public static string Ruta{get{ string d=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Violeta"); Directory.CreateDirectory(d); return Path.Combine(d,"registro.txt"); }}
  public static void Anotar(string s){ try{ File.AppendAllText(Ruta,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ")+s+Environment.NewLine);}catch{} } }
}
