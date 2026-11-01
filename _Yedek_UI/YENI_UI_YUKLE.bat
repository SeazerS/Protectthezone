@echo off
chcp 65001 >nul
rem Unity KAPALIYKEN calistirin. Yeni UI'yi (sahne + GameManager.cs + GeriBildirimHUD.cs) yukler.
echo UYARI: Bu yedek 29.10 tarihli ve projeden ESKI. Sonraki turlardaki degisiklikler
echo (dalga dengesi, yanki, isabet isareti, sahne duzeltmeleri) silinir.
set /p CEVAP=Yine de devam etmek icin E yazip Enter'a basin:
if /I not "%CEVAP%"=="E" (
    echo Vazgecildi, hicbir dosya degismedi.
    pause
    exit /b
)
set P=%~dp0..
copy /Y "%~dp0Yeni\SampleScene.unity" "%P%\Assets\Scenes\SampleScene.unity"
copy /Y "%~dp0Yeni\GameManager.cs" "%P%\Assets\Script\GameManager.cs"
copy /Y "%~dp0Yeni\GeriBildirimHUD.cs" "%P%\Assets\Script\GeriBildirimHUD.cs"
echo.
echo Yeni UI geri yuklendi. Unity'yi acabilirsiniz.
pause
