@echo off
rem Builds RoombaCleanUp.exe with the C# compiler that ships with Windows. Nothing to install.
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /out:RoombaCleanUp.exe /win32icon:roomba.ico /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
if errorlevel 1 (
  echo BUILD FAILED
  exit /b 1
)
echo Built RoombaCleanUp.exe
