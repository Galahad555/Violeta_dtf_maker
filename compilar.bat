@echo off
rem Compila Violeta con el compilador que ya trae Windows. No hace falta instalar nada.
rem Builds Violeta with the compiler that ships with Windows. Nothing to install.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist dist mkdir dist
set REFS=/r:System.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll /r:System.Windows.Forms.dll
"%CSC%" /nologo /codepage:65001 /resource:CAMBIOS.md,CAMBIOS.md /target:winexe /optimize+ /win32icon:src\icono.ico /out:dist\Violeta.exe %REFS% src\*.cs || exit /b 1
"%CSC%" /nologo /codepage:65001 /resource:CAMBIOS.md,CAMBIOS.md /main:Pruebas /out:dist\Pruebas.exe %REFS% src\*.cs tests\*.cs || exit /b 1
echo OK: dist\Violeta.exe
