using System; using System.Collections.Generic; using System.Linq;
namespace Violeta {
public class Pieza { public double W,H,X,Y; public bool Girada; public int Id; }
/// Acomoda rectangulos en una tira de ancho fijo, buscando el largo minimo.
public static class Acomodo {
  public static double Calcular(List<Pieza> ps,double ancho,double sep,bool girar){
    foreach(var p in ps) if(Math.Min(p.W,girar?p.H:p.W)>ancho+.001) throw new AvisoException("Hay un diseño de {0:0.0} cm de ancho que no entra en la plancha de {1:0.0} cm.",p.W/10,ancho/10);
    List<Pieza> mejor=null; double ml=1e18;
    var ord=new Func<Pieza,double>[]{p=>-Math.Max(p.W,p.H),p=>-p.H,p=>-p.W,p=>-p.W*p.H};
    foreach(var o in ord) for(int modo=0;modo<(girar?3:1);modo++){ var c=ps.OrderBy(o).Select(p=>new Pieza{W=p.W,H=p.H,Id=p.Id}).ToList(); double l=Tira(c,ancho,sep,girar,modo); if(l<ml-1e-6){ml=l;mejor=c;} }
    foreach(var c in mejor){ var p=ps.First(z=>z.Id==c.Id); p.X=c.X;p.Y=c.Y;p.Girada=c.Girada; } return ml; }
  // Perfil ("skyline"): cada pieza va al lugar mas alto posible de la hoja.
  static double Tira(List<Pieza> ps,double A,double sep,bool girar,int modo){
    double T=A+sep; var sk=new List<double[]>{new[]{0.0,0.0,T}}; double largo=0; // x, y, ancho
    foreach(var p in ps){ double by=1e18,bx=0; bool bg=false; bool ok=false;
      for(int g=0;g<(girar?2:1);g++){ double w=(g==1?p.H:p.W)+sep,h=(g==1?p.W:p.H)+sep; if(w>T+1e-6)continue;
        if(modo==1&&w<h&&h<=T)continue; if(modo==2&&w>h&&h<=T&&girar)continue;
        for(int i=0;i<sk.Count;i++){ double x=sk[i][0]; if(x+w>T+1e-6)break; double y=0; for(int j=i;j<sk.Count&&sk[j][0]<x+w-1e-6;j++)y=Math.Max(y,sk[j][1]);
          if(y+h<by-1e-6){by=y+h;bx=x;bg=g==1;ok=true;} } }
      if(!ok) return 1e17; double W=(bg?p.H:p.W)+sep,H=(bg?p.W:p.H)+sep; p.X=bx;p.Y=by-H;p.Girada=bg; largo=Math.Max(largo,by-sep);
      var n=new List<double[]>(); foreach(var s in sk){ double a=s[0],b=s[0]+s[2]; if(b<=bx+1e-6||a>=bx+W-1e-6){n.Add(s);continue;} if(a<bx-1e-6)n.Add(new[]{a,s[1],bx-a}); if(b>bx+W+1e-6)n.Add(new[]{bx+W,s[1],b-bx-W}); }
      n.Add(new[]{bx,by,W}); sk=n.OrderBy(s=>s[0]).ToList(); }
    return largo; }
}
}
