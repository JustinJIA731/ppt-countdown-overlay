@echo off
rem Build CountdownOverlay 20261217 upgrade release (does not touch the v1 files)
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
  set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
)
if not exist "%CSC%" (
  echo [error] csc.exe not found, .NET Framework 4.x is required
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 ^
  /out:CountdownOverlay_20261217.exe ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Drawing.dll ^
  CountdownOverlay_20261217.cs
if errorlevel 1 (
  echo [error] build failed
  exit /b 1
)
echo [ok] CountdownOverlay_20261217.exe built
endlocal
