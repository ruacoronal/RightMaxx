# Kur/kaldir betiklerini gercek menuye dokunmadan, ayri bir deneme anahtarinda sinar.
$ErrorActionPreference = 'Stop'
$env:RIGHTMAXX_DIL = 'tr'
$proje = Split-Path $PSScriptRoot
$ad = 'RightMaxxTest' + $PID; $kok = "Software\$ad\Classes"; $hedef = Join-Path $env:TEMP $ad; $hata = 0
$hkcu = [Microsoft.Win32.Registry]::CurrentUser
function Dene($ne, $kosul) { if ($kosul) { "  tamam  $ne" } else { "  HATA   $ne"; $script:hata++ } }
function Oku($yol, $deger = '') { $k = $hkcu.OpenSubKey("$kok\$yol"); if ($k) { $k.GetValue($deger, $null); $k.Close() } }
function Dokum($yol) { $k = $hkcu.OpenSubKey($yol); if (-not $k) { return }; "[$yol]"; foreach ($v in $k.GetValueNames() | Sort-Object) { "$v=$($k.GetValue($v))" }; foreach ($a in $k.GetSubKeyNames() | Sort-Object) { Dokum "$yol\$a" }; $k.Close() }
try {
    $k = $hkcu.CreateSubKey("$kok\*\shellex\ContextMenuHandlers\EPP"); $k.SetValue('', 'ozgun-deger'); $k.Close()
    $k = $hkcu.CreateSubKey("$kok\*\shell\ShareX"); $k.SetValue('', 'dokunma'); $k.Close()
    $once = (Dokum "Software\$ad") -join "`n"
    & "$proje\kur.ps1" -Hedef $hedef -Kok $kok
    $dll = Oku 'CLSID\{7B1E5C52-3D0A-4F6E-9C57-5A617A54494B}\InprocServer32'
    Dene 'DLL kayitli ve yerinde' ($dll -and (Test-Path $dll))
    Dene 'uc konuma baglandi' (@('AllFilesystemObjects','Drive','Directory\Background' | Where-Object { Oku "$_\shellex\ContextMenuHandlers\00RightMaxx" }).Count -eq 3)
    $degisen = @((Dokum "Software\$ad") | Where-Object { $_ -notin ($once -split "`n") })
    Dene 'yalniz kendi kayitlari eklendi, baska hicbir seye dokunulmadi' (@($degisen | Where-Object { $_ -match '^\[' -and $_ -notmatch '00RightMaxx|7B1E5C52|\\(CLSID|AllFilesystemObjects|Drive|Directory|Background|shellex|ContextMenuHandlers)\]$' }).Count -eq 0)
    Dene 'klasik menu ayarina dokunulmadi' ($null -eq (Oku 'CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32'))
    Dene 'eski 7-Zip ve EPP yerinde' ($null -eq (Oku '*\shellex\ContextMenuHandlers\7-Zip') -and (Oku '*\shellex\ContextMenuHandlers\EPP') -eq 'ozgun-deger')
    Dene 'ShareX oldugu gibi' ((Oku '*\shell\ShareX') -eq 'dokunma')
    Dene 'motor ve arac listesi yerinde' ((Test-Path "$hedef\RightMaxx.exe") -and (Get-Content "$hedef\araclar.txt").Count -gt 3)
    Add-Content "$hedef\menu.txt" '# benim satirim' -Encoding UTF8
    & "$proje\kur.ps1" -Hedef $hedef -Kok $kok | Out-Null
    Dene 'yeniden kurulum: duzenlenmis menu yedeklendi' (@(Get-ChildItem $hedef -Filter 'menu.yedek-*.txt').Count -eq 1)
    $kayit = @(Get-Content "$hedef\kurulum.json" -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ })
    Dene "yeniden kurulum: kayit yinelenmedi ($($kayit.Count))" (@($kayit | Group-Object { $_.yol + '|' + $_.ad } | Where-Object Count -gt 1).Count -eq 0 -and $kayit.Count -eq 6)
    & "$hedef\kaldir.ps1"
    Dene 'kaldirinca kayit defteri birebir eski halinde' (((Dokum "Software\$ad") -join "`n") -ceq $once)
    Dene 'program dosyalari silindi, menu.txt duruyor' (-not (Test-Path "$hedef\RightMaxx.exe") -and (Test-Path "$hedef\menu.txt"))
} finally { $hkcu.DeleteSubKeyTree("Software\$ad", $false); if (Test-Path $hedef) { Remove-Item $hedef -Recurse -Force } }
if ($hata) { "SONUC: $hata HATA"; exit 1 } else { 'SONUC: TAMAM' }
