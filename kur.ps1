# RightMaxx kurulumu: sag tik menusune tek bir alt menu ekler, var olan ogelere dokunmaz. Yonetici gerekmez; yalnizca bu kullanici icin kurar.
# Kaldirmak icin: kurulum klasorundeki kaldir.ps1
param(
    [string]$Hedef = (Join-Path $env:USERPROFILE 'RightMaxx'),
    [string]$Kok = 'Software\Classes'       # HKCU altinda; testler baska bir anahtar verir
)
$ErrorActionPreference = 'Stop'
$en = $env:RIGHTMAXX_DIL -eq 'en' -or ($env:RIGHTMAXX_DIL -ne 'tr' -and (Get-UICulture).TwoLetterISOLanguageName -ne 'tr')
$kimlik = '{7B1E5C52-3D0A-4F6E-9C57-5A617A54494B}'
$kaynak = Join-Path $PSScriptRoot 'cikti'
foreach ($d in 'RightMaxx.exe','RightMaxx.dll','menu.txt') { if (-not (Test-Path (Join-Path $kaynak $d))) { throw $(if ($en) { "Missing file: $d (run derle.ps1 first)" } else { "Eksik dosya: $d (once derle.ps1)" }) } }

# ---- Dosyalar
New-Item -ItemType Directory -Force $Hedef | Out-Null
Copy-Item "$kaynak\RightMaxx.exe" $Hedef -Force
Copy-Item "$PSScriptRoot\kaldir.ps1" $Hedef -Force
$menu = Join-Path $Hedef 'menu.txt'
if ((Test-Path $menu) -and (Get-FileHash $menu).Hash -ne (Get-FileHash "$kaynak\menu.txt").Hash) {
    Copy-Item $menu (Join-Path $Hedef ("menu.yedek-{0:yyyyMMdd-HHmmss}.txt" -f (Get-Date)))
}
Copy-Item "$kaynak\menu.txt" $menu -Force
# DLL adi icerige gore degisir: Explorer eskisini kilitli tutarken de guncelleme yapilabilir.
$dll = Join-Path $Hedef ('RightMaxx-' + (Get-FileHash "$kaynak\RightMaxx.dll").Hash.Substring(0, 8) + '.dll')
if (-not (Test-Path $dll)) { Copy-Item "$kaynak\RightMaxx.dll" $dll }
Get-ChildItem $Hedef -Filter 'RightMaxx-*.dll' | Where-Object FullName -ne $dll | ForEach-Object { try { Remove-Item $_.FullName -ErrorAction Stop } catch {} }
Start-Process (Join-Path $Hedef 'RightMaxx.exe') '--araclar' -Wait -WindowStyle Hidden

# ---- Kayit defteri (her degisikligin eski hali kurulum.json'a yazilir)
$hkcu = [Microsoft.Win32.Registry]::CurrentUser
$kayitYolu = Join-Path $Hedef 'kurulum.json'
$kayit = New-Object System.Collections.ArrayList
if (Test-Path $kayitYolu) { foreach ($k in (Get-Content $kayitYolu -Raw -Encoding UTF8 | ConvertFrom-Json)) { [void]$kayit.Add($k) } }
function Set-Deger([string]$yol, [string]$ad, [string]$deger) {
    $tam = "$Kok\$yol"
    $k = $hkcu.OpenSubKey($tam)
    $vardi = $null -ne $k
    $eski = $null
    if ($vardi) { $eski = $k.GetValue($ad, $null, 'DoNotExpandEnvironmentNames'); $k.Close() }
    if (-not ($kayit | Where-Object { $_.yol -eq $tam -and $_.ad -eq $ad })) {
        [void]$kayit.Add([pscustomobject]@{ yol = $tam; ad = $ad; vardi = $vardi; eski = $eski })
        # Once kaydet, sonra degistir: yarida kesilse bile geri alinabilir.
        ConvertTo-Json @($kayit) | Set-Content $kayitYolu -Encoding UTF8
    }
    $k = $hkcu.CreateSubKey($tam); $k.SetValue($ad, $deger); $k.Close()
}
Set-Deger "CLSID\$kimlik" '' 'RightMaxx'
Set-Deger "CLSID\$kimlik\InprocServer32" '' $dll
Set-Deger "CLSID\$kimlik\InprocServer32" 'ThreadingModel' 'Apartment'
foreach ($t in 'AllFilesystemObjects', 'Drive', 'Directory\Background') { Set-Deger "$t\shellex\ContextMenuHandlers\00RightMaxx" '' $kimlik }
if ($Kok -eq 'Software\Classes') {
    Add-Type -Namespace RightMaxx -Name Kabuk -MemberDefinition '[System.Runtime.InteropServices.DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, uint f, System.IntPtr a, System.IntPtr b);'
    [RightMaxx.Kabuk]::SHChangeNotify(0x8000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
}
Write-Output $(if ($en) { "RightMaxx installed: $Hedef" } else { "RightMaxx kuruldu: $Hedef" })
