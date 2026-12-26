# Percayai-Bernka.ps1 - memasang sertifikat penerbit "Bernka" agar tanda tangan Cloud Gaming dikenali Windows di komputer INI.
# Jalankan di PowerShell sebagai Administrator, dari folder yang berisi Bernka.cer.
# Pasang hanya di komputer milik Anda sendiri dan hanya bila Anda mempercayai penerbitnya.
$ErrorActionPreference = 'Stop'
$expected = 'CF818D76EF8F9C7F8D82E5B7CB16AA9A027ADD639AF97678BB6F2D6DEEB17EF6'
$file = Join-Path $PSScriptRoot 'Bernka.cer'
if (-not (Test-Path $file)) { throw "Bernka.cer tidak ditemukan di $PSScriptRoot" }
$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($file)
$sha = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($cert.RawData)).Replace('-', '')
if ($sha -ne $expected) { throw "Sidik jari sertifikat tidak cocok. File ini bukan sertifikat Bernka yang asli; dibatalkan." }
Write-Host "Sertifikat: $($cert.Subject)  berlaku sampai $($cert.NotAfter.ToString('dd MMM yyyy'))"
if ((Read-Host 'Percayai penerbit Bernka di komputer ini? (y/n)') -ne 'y') { Write-Host 'Dibatalkan.'; exit }
foreach ($store in 'Root', 'TrustedPublisher') {
    $s = New-Object System.Security.Cryptography.X509Certificates.X509Store($store, 'LocalMachine')
    $s.Open('ReadWrite'); $s.Add($cert); $s.Close()
}
Write-Host 'Selesai. Tanda tangan Bernka kini dikenali di komputer ini.'
Write-Host 'Untuk mencabut: certlm.msc > Trusted Root Certification Authorities dan Trusted Publishers > hapus sertifikat Bernka.'
