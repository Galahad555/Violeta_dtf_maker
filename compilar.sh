#!/bin/sh
# Compila en Linux/macOS con Mono. En Windows usar compilar.bat
set -e; cd "$(dirname "$0")"; mkdir -p dist
R="-r:System.Drawing -r:System.Core -r:Microsoft.CSharp -r:System.Windows.Forms"
mcs -nologo -langversion:5 -target:winexe -optimize+ -win32icon:src/icono.ico -out:dist/Violeta.exe $R src/*.cs
mcs -nologo -langversion:5 -main:Pruebas -out:dist/Pruebas.exe $R src/*.cs tests/*.cs
