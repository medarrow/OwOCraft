@echo off
rem Builds build\OwOCraft.exe with the C# compiler that is part of Windows. "test" builds the two for the tests instead, into OWO_OUT.
setlocal
set "R=%~dp0"
set "S=%R%src"
set "O=%R%build"
if defined OWO_OUT set "O=%OWO_OUT%"
if not exist "%O%" mkdir "%O%"
set RES=/win32icon:"%S%\setup.ico" /resource:"%S%\client.txt",client.txt /resource:"%S%\files.txt",files.txt /resource:"%R%docs\mods.json",mods.json /resource:"%S%\skin\hero.jpg",hero.jpg /resource:"%S%\skin\dark.png",dark.png /resource:"%S%\skin\ring.png",ring.png /resource:"%S%\skin\foot.png",foot.png /resource:"%S%\skin\bar.png",bar.png /resource:"%S%\skin\cracks.png",cracks.png /resource:"%S%\skin\tab.png",tab.png /resource:"%S%\skin\logo.png",logo.png /resource:"%S%\skin\logo-owo.png",logo-owo.png /resource:"%S%\skin\dark-mishi.png",dark-mishi.png /resource:"%S%\skin\dark-luna.png",dark-luna.png /resource:"%S%\skin\dark-owo.png",dark-owo.png
set CSC="%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 %RES% /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll
set SRC="%S%\Window.cs" "%S%\Mods.cs" "%S%\Core.cs" "%S%\Skin.cs" "%S%\Themes.cs" "%S%\Steps.cs" "%S%\Launcher.cs" "%S%\Worgen.cs"
if "%~1"=="test" goto test
%CSC% /define:SETUP /out:"%O%\OwOCraft.exe" %SRC% || exit /b 1
exit /b 0
:test
%CSC% /define:SETUP,TEST,NEWER /out:"%O%\OwOCraftTest2.exe" %SRC% || exit /b 1
%CSC% /define:SETUP,TEST /out:"%O%\OwOCraftTest.exe" %SRC% || exit /b 1
