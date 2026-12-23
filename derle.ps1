# Kaynaktan derler: cikti\RightMaxx.exe, cikti\RightMaxx.dll, cikti\menu.txt, cikti\araclar.txt ve hepsini iceren cikti\RightMaxx-Setup.exe
param([switch]$SadeceMotor)
$ErrorActionPreference = 'Stop'
$kok = $PSScriptRoot
$cikti = Join-Path $kok 'cikti'
New-Item -ItemType Directory -Force $cikti | Out-Null
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wm = "$env:WINDIR\System32\WinMetadata"
$ref = 'System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','System.Management.dll','System.Xml.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','Microsoft.CSharp.dll','Microsoft.VisualBasic.dll','System.Runtime.dll','System.Threading.Tasks.dll','System.IO.dll','System.Runtime.InteropServices.WindowsRuntime.dll' | ForEach-Object { "/r:$fw\$_" }
$ref += 'Media','Graphics','Foundation','Storage','Globalization' | ForEach-Object { "/r:$wm\Windows.$_.winmd" }
& "$fw\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe "/win32manifest:$kok\motor\RightMaxx.manifest" "/resource:$kok\dil\motor-en.txt,motor-en" "/out:$cikti\RightMaxx.exe" @ref "$kok\motor\*.cs"
if ($LASTEXITCODE -ne 0) { throw 'Motor derlenemedi.' }
if (-not $SadeceMotor) {
    $env:RUSTFLAGS = '-C target-feature=+crt-static'
    # Kisa klasorde derle: proje yolu uzunsa baglayici 260 karakter sinirina takilip yaniltici bir lto_plugin hatasi verir.
    $env:CARGO_TARGET_DIR = Join-Path $env:TEMP 'rightmaxx-derleme'
    & cargo build --release --offline --quiet --manifest-path "$kok\eklenti\Cargo.toml"
    if ($LASTEXITCODE -ne 0) { throw 'Eklenti derlenemedi.' }
    Copy-Item "$env:CARGO_TARGET_DIR\release\rightmaxx.dll" "$cikti\RightMaxx.dll" -Force
}
Copy-Item "$kok\menu.txt" $cikti -Force
Start-Process "$cikti\RightMaxx.exe" '--araclar' -Wait -WindowStyle Hidden
# Kurulum exe'si: araclar.txt girmez, o liste her bilgisayarda yeniden cikarilir.
$gomulu = 'RightMaxx.exe','RightMaxx.dll','menu.txt' | ForEach-Object { "/resource:$cikti\$_,$_" }
& "$fw\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe "/win32manifest:$kok\motor\RightMaxx.manifest" "/win32icon:$kok\kurulum\rightmaxx.ico" "/resource:$kok\kurulum\rightmaxx.ico,simge" @gomulu "/out:$cikti\RightMaxx-Setup.exe" /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "$kok\kurulum\Kurulum.cs"
if ($LASTEXITCODE -ne 0) { throw 'Kurulum exe derlenemedi.' }
"Hazir: $cikti"
