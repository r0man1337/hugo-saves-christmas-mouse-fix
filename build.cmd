@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Missing .NET Framework C# compiler.
  exit /b 1
)
if not exist dist mkdir dist
"%CSC%" /nologo /target:exe /platform:anycpu /optimize+ /warnaserror+ /r:System.IO.Compression.dll /out:dist\HugoMouseFix.exe src\*.cs
if errorlevel 1 exit /b 1
echo Built dist\HugoMouseFix.exe
