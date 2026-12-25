#!/bin/sh
# Compila en Linux/macOS con Mono, contra las bibliotecas de referencia oficiales de .NET Framework.
# (Las de Mono no sirven: ubican algunos tipos en otro archivo y el programa falla en Windows.)
# En Windows usar compilar.bat
set -e; cd "$(dirname "$0")"; mkdir -p dist
REF="${NETFX_REF:-dist/net45/build/.NETFramework/v4.5}"
if [ ! -f "$REF/mscorlib.dll" ]; then
  curl -sSL -o dist/net45.zip https://www.nuget.org/api/v2/package/Microsoft.NETFramework.ReferenceAssemblies.net45/1.0.3
  unzip -qo dist/net45.zip -d dist/net45
fi
R="-nostdlib -noconfig -lib:$REF -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:Microsoft.CSharp.dll -r:System.Windows.Forms.dll"
mcs -nologo -langversion:5 -target:winexe -optimize+ -win32icon:src/icono.ico -out:dist/Violeta.exe $R src/*.cs
mcs -nologo -langversion:5 -main:Pruebas -out:dist/Pruebas.exe $R src/*.cs tests/*.cs
