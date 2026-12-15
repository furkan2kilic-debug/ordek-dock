# OrdekDock.exe dosyasini derler (Windows'un kendi derleyicisiyle)
param([string]$Cikti = "$PSScriptRoot\OrdekDock.exe")
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = "$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\WPF\UIAutomationClient.dll", "$fw\WPF\UIAutomationTypes.dll", 'System.Xaml.dll', 'System.Net.Http.dll', 'System.Web.Extensions.dll', 'System.Core.dll', 'Microsoft.CSharp.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Management.dll', "$fw\System.Runtime.dll", "$fw\System.Runtime.WindowsRuntime.dll", "$fw\System.Runtime.InteropServices.WindowsRuntime.dll"
$refs += 'Foundation', 'Media', 'Storage', 'Devices' | ForEach-Object { "$env:windir\System32\WinMetadata\Windows.$_.winmd" }
& "$PSScriptRoot\dil-uret.ps1" -Sozluk "$PSScriptRoot\sozluk.tsv" -Cikti "$PSScriptRoot\Dil.cs" -AyarDosyasi ayarlar.json | Out-Null
$kaynak = 'Bilgi.cs', 'Dock.cs', 'Gorunum.cs', 'Pencereler.cs', 'Ayarlar.cs', 'Gosterge.cs', 'Medya.cs', 'Ada.cs', 'Tepsi.cs', 'Radyo.cs', 'Dil.cs', 'Deneme.cs' | ForEach-Object { "$PSScriptRoot\$_" }
& "$fw\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 /nowarn:0649,0169 "/win32icon:$PSScriptRoot\simge.ico" "/out:$Cikti" ($refs | ForEach-Object { "/r:$_" }) $kaynak
exit $LASTEXITCODE