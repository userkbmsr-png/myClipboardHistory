@echo off
rem Compileaza MyCH.vb -> MyCH.exe cu compilatorul VB din Windows (.NET Framework 4.x)
setlocal
set VBC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\vbc.exe
if not exist "%VBC%" set VBC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\vbc.exe
cd /d "%~dp0"
set ICON=
if exist MyCH.ico set ICON=/win32icon:MyCH.ico
"%VBC%" /nologo /target:winexe /out:MyCH.exe %ICON% /optimize+ /debug- /optionstrict+ /optionexplicit+ /optioninfer+ ^
  /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Xml.dll MyCH.vb
if errorlevel 1 (echo. & echo EROARE la compilare & pause & exit /b 1)
echo.
echo OK: %~dp0MyCH.exe
pause
