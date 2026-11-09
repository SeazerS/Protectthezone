param([string]$Cikti)
# Windows'un kendi Turkce sesi (OneCore Tolga) ile ham seslendirme: dosyaya yazar, hoparlore vermez.
[Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media, ContentType=WindowsRuntime] | Out-Null
[Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType=WindowsRuntime] | Out-Null
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Await($op, $tip) { $t = $asTaskGeneric.MakeGenericMethod($tip).Invoke($null, @($op)); $t.Wait(-1) | Out-Null; $t.Result }
$synth = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$voice = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object { $_.Language -like 'tr*' } | Select-Object -First 1
if ($voice -eq $null) { throw 'Turkce ses yok' }
$synth.Voice = $voice
New-Item -ItemType Directory -Force $Cikti | Out-Null

# ad | stil | metin  (stil: komuta = telsizdeki komutan, spiker = seri sunucusu)
$satirlar = @(
 @('baslangic','komuta','Komuta konuşuyor.<break time="350ms"/> İlk temas, sürü yaklaşıyor.<break time="300ms"/> Jeneratörler düşerse her şey biter. Hattı tut.'),
 @('dalga_1','komuta','Dalga bir.<break time="300ms"/> İlk temas. Sürü yaklaşıyor, savunma hattını tut.'),
 @('dalga_2','komuta','İkinci dalga.<break time="300ms"/> Karantina ihlali. Daha kalabalıklar, daha hızlılar.'),
 @('dalga_3','komuta','Üçüncü dalga.<break time="300ms"/> Parazit salgını. Çok hızlı koşarlar, önce onları indir.'),
 @('dalga_4','komuta','Dördüncü dalga.<break time="300ms"/> Kızıl alarm. Balkabağı dev geliyor, bombanı hazırla.'),
 @('dalga_5','komuta','Son dalga.<break time="350ms"/> Cellat sahada.<break time="250ms"/> Son savunma. Her şeyini ver.'),
 @('temiz_1','komuta','Dalga temizlendi.<break time="250ms"/> Nefes al, kutuları topla.'),
 @('temiz_2','komuta','Temiz.<break time="250ms"/> İyi iş. Hazırlan, sıradaki geliyor.'),
 @('temiz_3','komuta','Bölge sessiz.<break time="250ms"/> Mermini say, savunmayı onar.'),
 @('savunma_kritik','komuta','Savunma kritik!<break time="200ms"/> Jeneratörü onar, hemen!'),
 @('savunma_onarildi','komuta','Savunma onarıldı.<break time="200ms"/> Devam et.'),
 @('boss_ofke','komuta','Dikkat!<break time="200ms"/> Cellat öfkelendi, daha sert vuruyor.'),
 @('boss_songuc','komuta','Cellat çıldırdı!<break time="200ms"/> Son gücünü topluyor, durdur onu!'),
 @('boss_suru','komuta','Sürü çağırdı.<break time="200ms"/> Arkanı kolla!'),
 @('boss_yenildi','komuta','Cellat yenildi!<break time="250ms"/> Bitirdin.'),
 @('yanki_dogus','komuta','Yankı protokolü devrede.<break time="300ms"/> Önceki halin sahada, yanında savaşıyor.'),
 @('yanki_kayip','komuta','Kayıp yankı sahada.<break time="300ms"/> Kaybettiğin deneme seninle. Bu sefer daha iyisini kaydet.'),
 @('yanki_rezonans','komuta','Rezonans.<break time="200ms"/> Yankın güçlendi.'),
 @('kaybettin','komuta','Savunma düştü.<break time="400ms"/> Bölge kaybedildi.'),
 @('kazandin','komuta','Bölge temizlendi.<break time="350ms"/> Harika iş asker.<break time="300ms"/> Komuta çıkıyor.'),
 @('seri_cifte','spiker','Çifte!'),
 @('seri_uclu','spiker','Üçlü!'),
 @('seri_katliam','spiker','Katliam!'),
 @('seri_durdurulamaz','spiker','Durdurulamaz!'),
 @('seri_ordu','spiker','Tek kişilik ordu!'),
 @('kafadan','spiker','Kafadan!'),
 @('uzak_atis','spiker','Uzak atış!')
)
foreach ($s in $satirlar) {
  $ad = $s[0]; $stil = $s[1]; $metin = $s[2]
  $prosody = if ($stil -eq 'komuta') { 'rate="-8%" pitch="-12%"' } else { 'rate="+4%" pitch="-5%" volume="loud"' }
  $ssml = '<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="tr-TR"><prosody ' + $prosody + '>' + $metin + '</prosody></speak>'
  $stream = Await ($synth.SynthesizeSsmlToStreamAsync($ssml)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
  $size = [uint32]$stream.Size
  $reader = New-Object Windows.Storage.Streams.DataReader($stream.GetInputStreamAt(0))
  Await ($reader.LoadAsync($size)) ([UInt32]) | Out-Null
  $bytes = New-Object byte[] $size
  $reader.ReadBytes($bytes)
  [IO.File]::WriteAllBytes((Join-Path $Cikti ($ad + '.wav')), $bytes)
  "$ad $stil $size"
}
