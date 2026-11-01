@echo off
chcp 65001 >nul
rem Unity KAPALIYKEN calistirin. Eski UI'yi (sahne + GameManager.cs + GeriBildirimHUD.cs) geri yukler.
set P=%~dp0..
copy /Y "%~dp0Eski\SampleScene.unity" "%P%\Assets\Scenes\SampleScene.unity"
copy /Y "%~dp0Eski\GameManager.cs" "%P%\Assets\Script\GameManager.cs"
copy /Y "%~dp0Eski\GeriBildirimHUD.cs" "%P%\Assets\Script\GeriBildirimHUD.cs"
echo.
echo Eski UI geri yuklendi. Unity'yi acabilirsiniz.
pause
