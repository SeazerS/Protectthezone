# 09.12 aksam (kullanici: "unknown hard error hatasi cikiyor karsima, duzelt ve karsima cikarmayi birak"): arka plan isleri bu betikle baslar.
# Surecin hata kipi SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX | SEM_NOOPENFILEERRORBOX yapilir; alt surecler (Unity, Unity.ILPP.Trigger,
# python, ffmpeg) bunu devralir, sistem hata penceresi masaustune cikmaz (olay gunlugune duser). Neden: ayni anda 4-5 Unity x 8 golgelendirici
# derleyici konsolu masaustu yiginini tuketti, Unity.ILPP.Trigger baslarken cokup "Unknown Hard Error" penceresi acti. Ayni anda en cok 2 Unity.
# Start-Process powershell -WindowStyle Hidden -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','...\sessiz_baslat.ps1','-Komut',"& 'betik.ps1' -X y"
param([string]$Komut)
Add-Type -Namespace Ptz -Name Hata -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetErrorMode(uint kip);'
$null = [Ptz.Hata]::SetErrorMode(0x8003)
Invoke-Expression $Komut
