# Membuat gambar listing 1920x1080 dari aplikasi asli dengan data contoh.   .\gambar.ps1 -Exe <build STORETEST> -Ke <folder>
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Ke)
$ErrorActionPreference = 'Stop'; Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$Exe = (Resolve-Path $Exe).Path; New-Item -ItemType Directory $Ke -Force | Out-Null; $Ke = (Resolve-Path $Ke).Path
$tiru = Join-Path ([IO.Path]::GetTempPath()) 'cg-contoh'; New-Item -ItemType Directory $tiru -Force | Out-Null
# Nama game karangan, supaya gambar listing tidak memuat merek orang lain
Set-Content "$tiru\ml.cmd" "@echo off`r`necho Desktop`r`necho Balap Malam`r`necho Kebun Kecil`r`necho Kota Robot`r`necho Penjelajah Gua" -Encoding ascii
Set-Content "$tiru\ts.cmd" "@echo off`r`nif `"%1`"==`"ip`" echo 100.101.102.103`r`nif `"%1`"==`"ping`" for %%i in (24 22 23 22 21 23 22 22 24 22 21 22 23 22 22) do echo pong from pc-host (100.64.0.10) via 203.0.113.10:41641 in %%ims" -Encoding ascii
$env:CG_ML = "$tiru\ml.cmd"; $env:CG_TS = "$tiru\ts.cmd"; $env:CG_BUILD = '26100'; $env:CG_K = '1.5'
$data = "$env:APPDATA\CloudGaming"; New-Item -ItemType Directory $data -Force | Out-Null
'{"Host":"100.64.0.10","Guided":true,"Home":false}' | Set-Content "$data\client.json" -Encoding ascii
[Windows.Forms.Application]::EnableVisualStyles(); $a = [Reflection.Assembly]::LoadFrom($Exe); $s = [Reflection.BindingFlags]'Static,Instance,Public,NonPublic'
[void]$a.GetType('Ui').GetMethod('Init', $s).Invoke($null, @()); $f = [Activator]::CreateInstance($a.GetType('ClientForm'), $true)
function Tunggu($d) { $u = (Get-Date).AddSeconds($d); while ((Get-Date) -lt $u) { [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 40 } }
$go = $f.GetType(); while ($go -and -not $go.GetMethod('Go', $s)) { $go = $go.BaseType }; $go = $go.GetMethod('Go', $s)
$f.TopMost = $true; $f.Show(); Tunggu 8
$layar = [Windows.Forms.Screen]::PrimaryScreen.Bounds; Write-Host "Layar $($layar.Width)x$($layar.Height), jendela $($f.ClientSize)"
$n = 0
foreach ($h in @(@(0,'main'), @(1,'kualitas'), @(2,'cek-lag'), @(5,'controller'), @(6,'panduan'))) {
  $go.Invoke($f, @([int]$h[0])); if ($h[0] -eq 2) { [void]$f.GetType().GetMethod('Ping', $s).Invoke($f, @()); Tunggu 12 } else { Tunggu 3 }
  $n++; $c = $f.ClientSize; $o = $f.PointToScreen([Drawing.Point]::Empty)
  $j = New-Object Drawing.Bitmap $c.Width, $c.Height; $g = [Drawing.Graphics]::FromImage($j); $g.CopyFromScreen($o, [Drawing.Point]::Empty, $c); $g.Dispose()
  # Pastikan yang terpotret memang jendela aplikasi, utuh, bukan desktop atau jendela lain
  $kiri = $j.GetPixel(4, 4); $kanan = $j.GetPixel($c.Width - 4, $c.Height - 4); $utuh = $layar.Contains((New-Object Drawing.Rectangle $o, $c))
  if (-not $utuh -or $kiri.ToArgb() -ne [Drawing.Color]::FromArgb(29,32,39).ToArgb() -or $kanan.ToArgb() -ne [Drawing.Color]::FromArgb(19,21,26).ToArgb()) { throw "Potret $($h[1]) salah: utuh=$utuh kiri=$kiri kanan=$kanan" }
  $b = New-Object Drawing.Bitmap 1920, 1080; $g = [Drawing.Graphics]::FromImage($b); $r = New-Object Drawing.Rectangle 0, 0, 1920, 1080
  $w = New-Object Drawing.Drawing2D.LinearGradientBrush $r, ([Drawing.Color]::FromArgb(52,68,38)), ([Drawing.Color]::FromArgb(11,13,16)), 50; $g.FillRectangle($w, $r)
  $g.DrawImageUnscaled($j, [int]((1920 - $c.Width) / 2), [int]((1080 - $c.Height) / 2)); $g.Dispose()
  $b.Save("$Ke\$n-$($h[1]).png", [Drawing.Imaging.ImageFormat]::Png)
}
function Isi($nama) { $f.GetType().GetField($nama, $s).GetValue($f) }
$g = Isi 'games'; $st = (Isi 'lState').Text; $lag = (Isi 'lLag').Text; $jalur = (Isi 'lPath').Text
if ($g.Items.Count -ne 5 -or $lag -notlike 'Rata-rata 2*') { throw "Data contoh tidak tampil: $($g.Items.Count) game, $st, $lag" }
Write-Host "::notice title=Gambar listing::$n gambar 1920x1080, jendela $($f.ClientSize.Width)x$($f.ClientSize.Height) di layar $($layar.Width)x$($layar.Height). $st | $lag | $jalur"
# Halaman PC host: tombol Salin tautan harus mengisi papan klip dengan tautan installer
function Cari($c, $t) { foreach ($x in $c.Controls) { if ($x.Text -eq $t) { return $x }; $r = Cari $x $t; if ($r) { return $r } } }
$go.Invoke($f, @([int]7)); Tunggu 1; [Windows.Forms.Clipboard]::Clear(); $b = Cari $f 'Salin tautan'; $b.PerformClick(); Tunggu 1; $isi = [Windows.Forms.Clipboard]::GetText()
if ($b.Text -ne 'Tersalin' -or $isi -notlike 'https://github.com/*/releases/latest/download/CloudGaming-Setup.exe') { throw "Salin tautan gagal: '$($b.Text)' '$isi'" }
$q = [Net.WebRequest]::Create($isi); $q.Method = 'HEAD'; $q.UserAgent = 'CloudGaming-uji'; $w = $q.GetResponse(); $besar = $w.ContentLength; $w.Close(); if ($besar -lt 100000) { throw "Tautan installer: $besar byte" }
Write-Host "::notice title=PC host::Tautan tersalin dan bisa diunduh ($besar byte): $isi"
$f.Close(); Remove-Item $data -Recurse -Force
