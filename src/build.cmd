@echo off
setlocal
pushd "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
"%fx%\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /win32icon:hat.ico /resource:"..\plugins\snowcap\assets\hat.png",hat.png /out:"..\plugins\snowcap\Snowcap.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"%fx%\WPF\WindowsBase.dll" /r:"%fx%\WPF\UIAutomationTypes.dll" /r:"%fx%\WPF\UIAutomationClient.dll" Snowcap.cs Composer.cs Theme.cs Art.cs Layer.cs
set "result=%errorlevel%"
popd
exit /b %result%

