# Kurulum exe'sini sessiz kipte, gercek menuye dokunmadan ayri bir deneme anahtarinda sinar.
$ErrorActionPreference = 'Stop'
$env:RIGHTMAXX_DIL = 'tr'
$proje = Split-Path $PSScriptRoot
$ad = 'RightMaxxTest' + $PID; $kok = "Software\$ad\Classes"; $hedef = Join-Path $env:TEMP $ad; $hata = 0
$hkcu = [Microsoft.Win32.Registry]::CurrentUser
function Dene($ne, $kosul) { if ($kosul) { "  tamam  $ne" } else { "  HATA   $ne"; $script:hata++ } }
function Oku($yol, $deger = '') { $k = $hkcu.OpenSubKey("$kok\$yol"); if ($k) { $k.GetValue($deger, $null); $k.Close() } }
function Dokum($yol) { $k = $hkcu.OpenSubKey($yol); if (-not $k) { return }; "[$yol]"; foreach ($v in $k.GetValueNames() | Sort-Object) { "$v=$($k.GetValue($v))" }; foreach ($a in $k.GetSubKeyNames() | Sort-Object) { Dokum "$yol\$a" }; $k.Close() }
function Setup([string[]]$ek) { $p = Start-Process "$proje\cikti\RightMaxx-Setup.exe" (@('/sessiz', "/hedef=`"$hedef`"", "/kok=$kok") + @($ek | Where-Object { $_ })) -Wait -PassThru; $p.ExitCode }
Add-Type -Namespace RmTest -Name K -MemberDefinition '[DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr LoadLibrary(string y); [DllImport("kernel32")] public static extern bool FreeLibrary(IntPtr h);'
try {
    $k = $hkcu.CreateSubKey("$kok\*\shellex\ContextMenuHandlers\EPP"); $k.SetValue('', 'ozgun-deger'); $k.Close()
    $k = $hkcu.CreateSubKey("$kok\*\shell\ShareX"); $k.SetValue('', 'dokunma'); $k.Close()
    $hkcu.CreateSubKey("$kok\Directory\Background\shellex").Close()   # onceden bos duran anahtar: kaldirma bunu silmemeli
    $once = (Dokum "Software\$ad") -join "`n"

    Dene 'sessiz kurulum basarili' ((Setup) -eq 0)
    $dll = Oku 'CLSID\{7B1E5C52-3D0A-4F6E-9C57-5A617A54494B}\InprocServer32'
    Dene 'DLL kayitli ve yerinde' ($dll -and (Test-Path $dll))
    Dene 'uc konuma baglandi' (@('AllFilesystemObjects','Drive','Directory\Background' | Where-Object { Oku "$_\shellex\ContextMenuHandlers\00RightMaxx" }).Count -eq 3)
    $degisen = @((Dokum "Software\$ad") | Where-Object { $_ -notin ($once -split "`n") })
    Dene 'yalniz kendi kayitlari eklendi' (@($degisen | Where-Object { $_ -match '^\[' -and $_ -notmatch '00RightMaxx|7B1E5C52|\\Uninstall|\\(CLSID|AllFilesystemObjects|Drive|Directory|Background|shellex|ContextMenuHandlers)\]$' }).Count -eq 0)
    Dene 'EPP ve ShareX oldugu gibi' ((Oku '*\shellex\ContextMenuHandlers\EPP') -eq 'ozgun-deger' -and (Oku '*\shell\ShareX') -eq 'dokunma')
    Dene 'motor ve arac listesi yerinde' ((Test-Path "$hedef\RightMaxx.exe") -and (Get-Content "$hedef\araclar.txt").Count -gt 3)
    Dene 'kurulan dosyalar derlenenle ayni' ((Get-FileHash "$hedef\RightMaxx.exe").Hash -eq (Get-FileHash "$proje\cikti\RightMaxx.exe").Hash -and (Get-FileHash $dll).Hash -eq (Get-FileHash "$proje\cikti\RightMaxx.dll").Hash)
    Dene 'Yuklu uygulamalar kaydi dogru' ((Oku 'Uninstall\RightMaxx' 'UninstallString') -eq "`"$hedef\RightMaxx-Setup.exe`" /kaldir" -and (Oku 'Uninstall\RightMaxx' 'InstallLocation') -eq $hedef -and (Oku 'Uninstall\RightMaxx' 'EstimatedSize') -gt 1000)

    Add-Content "$hedef\menu.txt" '# benim satirim' -Encoding UTF8
    $n = @(Get-Content "$hedef\kurulum.json" -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ }).Count
    $h = [RmTest.K]::LoadLibrary($dll); Dene 'DLL kullanimda (Explorer gibi)' ($h -ne [IntPtr]::Zero)
    Dene 'kullanimdayken guncelleme basarili' ((Setup) -eq 0)
    Dene 'guncelleme: duzenlenmis menu yedeklendi' (@(Get-ChildItem $hedef -Filter 'menu.yedek-*.txt' | Where-Object { (Get-Content $_.FullName -Tail 1) -match 'benim satirim' }).Count -eq 1)
    $kayit = @(Get-Content "$hedef\kurulum.json" -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ })
    Dene "guncelleme: kayit yinelenmedi ($($kayit.Count))" ($kayit.Count -eq $n -and @($kayit | Group-Object { $_.yol + '|' + $_.ad } | Where-Object Count -gt 1).Count -eq 0)

    New-Item -ItemType Directory -Force "$hedef\veri\yedek" | Out-Null; Set-Content "$hedef\veri\yedek\a.txt" 'yedek'; Set-Content "$hedef\veri\son.txt" 'x'
    # Kurulu kopyanin kendisi kaldirir: Windows'un "Yuklu uygulamalar" listesi de boyle cagirir.
    $p = Start-Process "$hedef\RightMaxx-Setup.exe" "/kaldir /sessiz /kok=$kok" -Wait -PassThru
    Dene 'kullanimdayken kaldirma basarili' ($p.ExitCode -eq 0)
    Dene 'kayit defteri birebir eski halinde' (((Dokum "Software\$ad") -join "`n") -ceq $once)
    $kalan = @(Get-ChildItem $hedef -Recurse -File | ForEach-Object Name | Sort-Object)
    Dene "yalniz kullanicinin dosyalari kaldi ($($kalan -join ', '))" ($kalan.Count -eq 2 -and $kalan[0] -eq 'a.txt' -and $kalan[1] -like 'menu.yedek-*')
    [void][RmTest.K]::FreeLibrary($h); Remove-Item $hedef -Recurse -Force

    Dene 'temiz kurulum + kaldirma iz birakmadi' ((Setup) -eq 0 -and (Setup '/kaldir') -eq 0 -and -not (Test-Path $hedef) -and ((Dokum "Software\$ad") -join "`n") -ceq $once)
    New-Item -ItemType Directory -Force "$hedef\RightMaxx.exe" | Out-Null   # ayni adda klasor: motor yazilamaz
    Dene 'yarida kalan kurulum hata bildirdi, kayit defteri temiz' ((Setup) -eq 1 -and ((Dokum "Software\$ad") -join "`n") -ceq $once)
} finally {
    $hkcu.DeleteSubKeyTree("Software\$ad", $false); if (Test-Path $hedef) { Remove-Item $hedef -Recurse -Force }
    Get-ChildItem $env:TEMP -Filter 'rightmaxx-eski-*.tmp' | ForEach-Object { try { Remove-Item $_.FullName -ErrorAction Stop } catch {} }
}
if ($hata) { "SONUC: $hata HATA"; exit 1 } else { 'SONUC: TAMAM' }
