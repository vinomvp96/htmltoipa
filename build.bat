@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo ERROR: .NET Framework 4.x csc.exe not found at %CSC%
    exit /b 1
)

if not exist "build" mkdir build

echo [1/2] Building HtmlToIpa.exe...
"%CSC%" /nologo /target:winexe /optimize+ ^
  /out:build\HtmlToIpa.exe ^
  /reference:System.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.IO.Compression.dll ^
  /reference:System.IO.Compression.FileSystem.dll ^
  src\Program.cs src\MainForm.cs src\IpaBuilder.cs

if %ERRORLEVEL% neq 0 (
    echo Build of HtmlToIpa.exe failed!
    exit /b %ERRORLEVEL%
)

echo [2/2] Building HtmlToIpa-Setup.exe (Windows Installer)...
"%CSC%" /nologo /target:winexe /optimize+ ^
  /out:build\HtmlToIpa-Setup.exe ^
  /reference:System.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:Microsoft.CSharp.dll ^
  /resource:build\HtmlToIpa.exe,HtmlToIpa.exe ^
  /resource:README.md,README.md ^
  /resource:ios-template\AppDelegate.swift,AppDelegate.swift ^
  installer\SetupForm.cs

if %ERRORLEVEL% neq 0 (
    echo Build of HtmlToIpa-Setup.exe failed!
    exit /b %ERRORLEVEL%
)

echo Build succeeded:
echo   - build\HtmlToIpa.exe
echo   - build\HtmlToIpa-Setup.exe
endlocal
