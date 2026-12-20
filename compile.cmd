@echo off
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
for /r "%SystemRoot%\Microsoft.NET\assembly\GAC_MSIL\System.Speech" %%f in (System.Speech.dll) do if exist "%%f" set "speech=%%f"
"%fx%\csc.exe" /nologo /target:winexe /platform:anycpu /optimize /out:FreefallCompanion.dll /lib:"%fx%\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,UIAutomationClient.dll,UIAutomationTypes.dll,"%speech%" /resource:Panel.xaml /resource:Drop.xaml Companion.cs

