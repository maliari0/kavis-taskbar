@echo off
cd /d "%~dp0"
set "F=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
"%F%\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /r:"%F%\WPF\WindowsBase.dll" /r:"%F%\WPF\PresentationCore.dll" /r:"%F%\WPF\PresentationFramework.dll" /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /platform:x64 /r:Microsoft.CSharp.dll /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:"%SystemRoot%\System32\WinMetadata\Windows.Media.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.Storage.winmd" /r:"%F%\WPF\UIAutomationClient.dll" /r:"%F%\WPF\UIAutomationTypes.dll" /r:"%SystemRoot%\System32\WinMetadata\Windows.UI.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.ApplicationModel.winmd" /win32icon:Kavis.ico /out:Kavis.exe Kavis.cs Panel.cs Control.cs Visuals.cs Dock.cs Shell.cs Main.cs Art.cs Alerts.cs Playback.cs Mini.cs Prefs.cs Search.cs Desktop.cs Apps.cs Catalog.cs Media.cs Island.cs Launch.cs Tools.cs Spectrum.cs Rim.cs Welcome.cs Layout.cs Mixer.cs Settings.cs Notify.cs Checks.cs Actions.cs Clean.cs Other.cs Quiet.cs Editor.cs CleanerPanel.cs Revolver.cs RevPrefs.cs RevView.cs CleanStyle.cs Notch.cs NotchLight.cs NotchPrefs.cs RevPolish.cs Checks13.cs Live.cs Screens.cs Bench.cs Volume.cs Wallpaper.cs Toggle.cs Overview.cs Carry.cs Switcher.cs Clips.cs Fog.cs /r:Microsoft.VisualBasic.dll /r:"%SystemRoot%\System32\WinMetadata\Windows.Networking.winmd" /r:System.Management.dll /r:System.Data.dll /r:"%SystemRoot%\System32\WinMetadata\Windows.Devices.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.Foundation.winmd"










