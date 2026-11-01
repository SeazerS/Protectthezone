@echo off
chcp 65001 >nul
rem Unity KAPALIYKEN calistirin. Eski UI'yi (sahne + GameManager.cs + GeriBildirimHUD.cs) geri yukler.
echo UYARI: Bu yedek 26.10 tarihli ve projeden ESKI. Sonraki turlardaki degisiklikler
echo (dalga dengesi, ana menu, yanki, isabet isareti, sahne duzeltmeleri) silinir ve proje derlenmez.
set /p CEVAP=Yine de devam etmek icin E yazip Enter'a basin:
if /I not "%CEVAP%"=="E" (
    echo Vazgecildi, hicbir dosya degismedi.
    pause
    exit /b
)
set P=%~dp0..
copy /Y "%~dp0Eski\SampleScene.unity" "%P%\Assets\Scenes\SampleScene.unity"
copy /Y "%~dp0Eski\GameManager.cs" "%P%\Assets\Script\GameManager.cs"
copy /Y "%~dp0Eski\GeriBildirimHUD.cs" "%P%\Assets\Script\GeriBildirimHUD.cs"
echo.
echo Eski UI geri yuklendi. Unity'yi acabilirsiniz.
pause
