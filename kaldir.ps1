# RightMaxx'i kaldirir ve kayit defterini kurulumdan onceki haline getirir.
param([string]$Hedef = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$en = $env:RIGHTMAXX_DIL -eq 'en' -or ($env:RIGHTMAXX_DIL -ne 'tr' -and (Get-UICulture).TwoLetterISOLanguageName -ne 'tr')
$kayitYolu = Join-Path $Hedef 'kurulum.json'
if (-not (Test-Path $kayitYolu)) { throw $(if ($en) { "Installation record not found: $kayitYolu" } else { "Kurulum kaydi bulunamadi: $kayitYolu" }) }
$hkcu = [Microsoft.Win32.Registry]::CurrentUser
$kayit = @(Get-Content $kayitYolu -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ })
[array]::Reverse($kayit)
foreach ($d in $kayit) {
    $k = $hkcu.OpenSubKey($d.yol, $true)
    if ($null -eq $k) { continue }
    if ($null -eq $d.eski) { $k.DeleteValue($d.ad, $false) } else { $k.SetValue($d.ad, $d.eski) }
    $k.Close()
}
# Kurulumun actigi, artik bos kalan anahtarlari sil (ust anahtarlar dahil; dolu olana dokunma).
foreach ($d in $kayit | Where-Object { -not $_.vardi }) {
    $y = $d.yol
    while ($y -and $y -notmatch '^Software(\\Classes)?$') {
        $k = $hkcu.OpenSubKey($y)
        if ($null -ne $k) { $dolu = $k.SubKeyCount + $k.ValueCount; $k.Close(); if ($dolu -gt 0) { break }; $hkcu.DeleteSubKey($y, $false) }
        $y = $y.Substring(0, $y.LastIndexOf('\'))
    }
}
Remove-Item $kayitYolu
Add-Type -Namespace RightMaxx -Name Kabuk2 -MemberDefinition '[System.Runtime.InteropServices.DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, uint f, System.IntPtr a, System.IntPtr b);'
[RightMaxx.Kabuk2]::SHChangeNotify(0x8000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
$kilitli = $false
foreach ($d in Get-ChildItem $Hedef -File | Where-Object Name -match '^(RightMaxx.*\.(exe|dll)|araclar\.txt)$') { try { Remove-Item $d.FullName -ErrorAction Stop } catch { $kilitli = $true } }
Write-Output $(if ($en) { 'RightMaxx removed.' } else { 'RightMaxx kaldirildi.' })
if ($kilitli) { Write-Output $(if ($en) { "Explorer is still using the extension; sign out and back in, then you can delete this folder: $Hedef" } else { "Explorer eklentiyi hala kullaniyor; oturumu kapatip actiktan sonra su klasoru silebilirsin: $Hedef" }) }
else { Write-Output $(if ($en) { "Your own menu.txt and text backups are still in this folder, delete it if you like: $Hedef" } else { "Kendi menu.txt dosyan ve metin yedeklerin su klasorde duruyor, istersen sil: $Hedef" }) }
