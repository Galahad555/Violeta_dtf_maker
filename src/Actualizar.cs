using System; using System.Diagnostics; using System.IO; using System.Net; using System.Reflection; using System.Security.Cryptography; using System.Text; using System.Text.RegularExpressions; using System.Threading; using System.Threading.Tasks;
namespace Violeta {
/// Lo que dice version.txt, el archivo que acompaña a cada version publicada en GitHub.
public class VersionNueva { public Version Numero; public string Sha256="",Es="",En=""; public string Nombre{get{return Actualizador.Corta(Numero);}} public string Cambios{get{return L.Ingles&&En!=""?En:Es;}} }
/// Busca, baja e instala versiones nuevas desde GitHub Releases. No manda ningun dato.
public static class Actualizador {
  public const string Repo="https://github.com/Galahad555/Violeta_dtf_maker"; public static string Origen=Repo+"/releases"; // las pruebas lo cambian por una carpeta
  public static Version Actual{get{return Completa(Assembly.GetExecutingAssembly().GetName().Version);}}
  static Version Completa(Version v){ return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision)); }
  public static string Corta(Version v){ return v.Major+"."+v.Minor+(v.Build>0||v.Revision>0?"."+Math.Max(0,v.Build):"")+(v.Revision>0?"."+v.Revision:""); }
  public static VersionNueva Leer(string t){ var n=new VersionNueva(); foreach(var l in t.Replace("\r","").Split('\n')){ int i=l.IndexOf('='); if(i<1)continue; string k=l.Substring(0,i).Trim().TrimStart('\uFEFF'),v=l.Substring(i+1).Trim(); if(k=="version"&&Regex.IsMatch(v,@"^\d{1,4}(\.\d{1,4}){1,3}$")) n.Numero=Completa(new Version(v)); else if(k=="sha256"&&Regex.IsMatch(v,"^[0-9a-fA-F]{64}$")) n.Sha256=v.ToLowerInvariant(); else if(k=="es") n.Es+=(n.Es==""?"":"\n")+"• "+v; else if(k=="en") n.En+=(n.En==""?"":"\n")+"• "+v; }
    if(n.Numero==null||n.Sha256=="") throw new AvisoException("La información de la versión nueva llegó incompleta. Probá más tarde."); return n; }
  class Cliente:WebClient { protected override WebRequest GetWebRequest(Uri u){ var r=base.GetWebRequest(u); r.Timeout=15000; var h=r as HttpWebRequest; if(h!=null) h.UserAgent="Violeta/"+Corta(Actual); return r; } }
  static Cliente Nuevo(){ try{ ServicePointManager.SecurityProtocol|=(SecurityProtocolType)3072; }catch{} return new Cliente{Encoding=Encoding.UTF8}; } // 3072 = TLS 1.2, que GitHub exige
  /// Devuelve la ultima version publicada, sea o no mas nueva.
  public static VersionNueva Buscar(){ using(var c=Nuevo()) return Leer(c.DownloadString(Origen+"/latest/download/version.txt")); }
  public static bool EsMasNueva(VersionNueva n){ return n.Numero>Actual; }
  /// Baja el programa al lado del actual y comprueba que sea exactamente el publicado.
  public static async Task<string> Bajar(VersionNueva n,string carpeta,Action<double> avance){ string f=Path.Combine(carpeta,"Violeta.nueva.exe"); if(File.Exists(f)) File.Delete(f); using(File.Create(f)){} // avisa enseguida si no se puede escribir
    try{ using(var c=Nuevo()){ c.DownloadProgressChanged+=(s,e)=>avance(e.TotalBytesToReceive>0?e.BytesReceived/(double)e.TotalBytesToReceive:0); await c.DownloadFileTaskAsync(new Uri(Origen+"/download/v"+n.Nombre+"/Violeta.exe"),f); }
      if(Huella(f)!=n.Sha256) throw new AvisoException("La descarga llegó dañada y no la instalé. Probá de nuevo."); var a=AssemblyName.GetAssemblyName(f); if(a.Name!="Violeta"||Completa(a.Version)!=n.Numero) throw new AvisoException("Lo que se bajó no es la versión {0} de Violeta, así que no la instalé.",n.Nombre); return f; }catch{ try{File.Delete(f);}catch{} throw; } }
  public static string Huella(string f){ using(var s=SHA256.Create()) using(var a=File.OpenRead(f)) return BitConverter.ToString(s.ComputeHash(a)).Replace("-","").ToLowerInvariant(); }
  /// Windows no deja pisar un programa abierto, pero si cambiarle el nombre: corre el viejo a un costado y pone el nuevo. Si algo falla, vuelve atras.
  public static void Cambiar(string exe,string nueva){ string vieja=Path.Combine(Path.GetDirectoryName(exe),"Violeta.anterior."+Guid.NewGuid().ToString("N").Substring(0,6)+".exe"); File.Move(exe,vieja); try{ File.Move(nueva,exe); }catch{ File.Move(vieja,exe); throw; } }
  /// Borra lo que quedo de una actualizacion. Espera un poco por si el programa viejo todavia se esta cerrando.
  public static void Limpiar(string carpeta){ for(int i=0;i<20;i++){ bool queda=false; try{ foreach(var f in Directory.GetFiles(carpeta,"Violeta.anterior.*.exe")) try{ File.Delete(f); }catch{ queda=true; } }catch{ return; } if(!queda) return; Thread.Sleep(500); } }
  static string Preferencia{get{ return Path.Combine(Path.GetDirectoryName(Registro.Ruta),"sin_buscar.txt"); }}
  public static bool BuscarAlAbrir{ get{ try{ return !File.Exists(Preferencia); }catch{ return true; } } set{ try{ if(value) File.Delete(Preferencia); else File.WriteAllText(Preferencia,""); }catch{} } }
  static string ArchivoVista{get{ return Path.Combine(Path.GetDirectoryName(Registro.Ruta),"version_vista.txt"); }}
  /// Ultima version que ya se le ofrecio a la persona: el cartel se abre solo una vez por version.
  public static string Vista{ get{ try{ return File.Exists(ArchivoVista)?File.ReadAllText(ArchivoVista).Trim():""; }catch{ return ""; } } set{ try{ File.WriteAllText(ArchivoVista,value); }catch{} } }
  /// Lo que CAMBIOS.md, que viaja adentro del programa, dice de esta version.
  public static string CambiosDeEsta(){ try{ using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("CAMBIOS.md")) using(var r=new StreamReader(s,Encoding.UTF8)){ var m=Regex.Match(r.ReadToEnd().Replace("\r",""),@"(?ms)^## "+Regex.Escape(Corta(Actual))+@"\n(.*?)(?=^## |\z)"); string t=""; foreach(Match x in Regex.Matches(m.Groups[1].Value,L.Ingles?"(?m)^- en: (.+)$":"(?m)^- es: (.+)$")) t+=(t==""?"":"\n")+"• "+x.Groups[1].Value; return t; } }catch{ return ""; } }
  public static void Abrir(string url){ Process.Start(new ProcessStartInfo(url){UseShellExecute=true}); }
}
}
