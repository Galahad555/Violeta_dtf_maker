#!/bin/sh
# Compila en Linux/macOS con el compilador oficial de Microsoft (Roslyn) corriendo sobre Mono, y contra
# las bibliotecas de referencia de .NET Framework. El compilador de Mono (mcs) genera codigo invalido con async.
# En Windows usar compilar.bat
set -e; cd "$(dirname "$0")"; mkdir -p dist
H="${VIOLETA_HERRAMIENTAS:-dist/herramientas}"; mkdir -p "$H"
bajar(){ [ -d "$H/$2" ] || { curl -sSL -o "$H/$2.zip" "https://www.nuget.org/api/v2/package/$1"; unzip -qo "$H/$2.zip" -d "$H/$2"; }; }
bajar Microsoft.NETFramework.ReferenceAssemblies.net45/1.0.3 net45
bajar Microsoft.Net.Compilers.Toolset/3.11.0 roslyn
REF="$H/net45/build/.NETFramework/v4.5"; CSC="$H/roslyn/tasks/net472/csc.exe"
R="-nostdlib -noconfig -codepage:65001 -langversion:5 -deterministic"
for d in mscorlib System System.Core System.Drawing Microsoft.CSharp System.Windows.Forms; do R="$R -r:$REF/$d.dll"; done
mono "$CSC" -nologo -resource:CAMBIOS.md,CAMBIOS.md -target:winexe -optimize+ -win32icon:src/icono.ico -out:dist/Violeta.exe $R src/*.cs
mono "$CSC" -nologo -resource:CAMBIOS.md,CAMBIOS.md -main:Pruebas -out:dist/Pruebas.exe $R src/*.cs tests/*.cs
