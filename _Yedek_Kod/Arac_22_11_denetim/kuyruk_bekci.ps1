# 09.12 aksam (Fable): hata pencereleri artik cikmadigi icin takilan is kendiliginden gorunmez. Bekci 20 sn'de bir bakar: kopyalarda calisan
# Unity'nin -logFile gunlugu 3 dakikadir 0 bayt ise sureci oldurur ve bekci.txt'ye yazar (kuyruk o isi hata sayar, yeniden kosu elle).
# Sessiz baslaticiyla: -Komut "& '...\kuyruk_bekci.ps1' -Cikti 'E:\ptz_out\...\bekci.txt' -Dakika 60"
param([string]$Cikti, [int]$Dakika = 60)
$bitis = (Get-Date).AddMinutes($Dakika)
"BASLADI $(Get-Date -Format s)" | Add-Content $Cikti
while ((Get-Date) -lt $bitis) {
    foreach ($p in Get-CimInstance Win32_Process -Filter "Name='Unity.exe'") {
        if ($p.CommandLine -notmatch 'ptz_kopya' -or $p.CommandLine -notmatch '-logFile\s+"?([^"]+?\.txt)') { continue }
        $log = $matches[1]
        $yas = (Get-Date) - $p.CreationDate
        $boy = if (Test-Path -LiteralPath $log) { (Get-Item -LiteralPath $log).Length } else { 0 }
        if ($yas.TotalSeconds -gt 180 -and $boy -eq 0) {
            try { Stop-Process -Id $p.ProcessId -Force -ErrorAction Stop } catch {}
            "OLDURULDU $(Get-Date -Format s) pid $($p.ProcessId) gunluk 0 bayt ($([int]$yas.TotalSeconds) sn): $log" | Add-Content $Cikti
        }
    }
    Start-Sleep -Seconds 20
}
"BITTI $(Get-Date -Format s)" | Add-Content $Cikti
