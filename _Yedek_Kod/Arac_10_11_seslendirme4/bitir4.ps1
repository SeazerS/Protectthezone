# 4. tur bitirme zinciri (uretim bittikten sonra): kalan olcum -> AST/DNSMOS -> secim + islem -> whisper GPU denetimi -> onnx denetimi
# -> drama ozeti -> tablo. ses calmaz. kullanim: powershell -File bitir4.ps1
$s = "C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
$env:HF_HOME = "$s\hf"; $env:PYTHONIOENCODING = "utf-8"; $env:PYTHONDONTWRITEBYTECODE = "1"
$py = "$s\tts_rocm\Scripts\python.exe"
$a = "$s\ses4\arac"; $aday = "$s\ses4\aday"; $son = "$s\ses4\son"
"== olcum4"; & $py "$a\olcum4.py" $aday 2>&1 | Select-String -Pattern " #\d+ hata|Error|Traceback" | Measure-Object | Select-Object -ExpandProperty Count
"== sec4"; $ps = @(); foreach ($i in 0,1,2) { $ps += Start-Process python -ArgumentList "-I","`"$a\sec4.py`"","`"$aday`"",$i,3 -RedirectStandardOutput "$s\ses4\sec4c_$i.log" -RedirectStandardError "$s\ses4\sec4c_$i.err" -PassThru -WindowStyle Hidden }; $ps | ForEach-Object { $_.WaitForExit() }
"== isle4"; python -I "$a\isle4.py" $aday $son
"== son_sec4"; & $py "$a\son_sec4.py" $son 2>&1 | Select-String -Pattern "drama|EKSIK|!!|Error|Traceback" | ForEach-Object { $_.Line }
"== onnx"; python -I "$a\onnx_kontrol.py" $son
"== drama tur4"; & $py "$a\drama.py" "TUR4 dramatik" "$son\*.wav" --json "$s\ses4\drama_tur4.json" 2>&1 | Select-String "^==" | ForEach-Object { $_.Line }
"== sentez ortalamalari"; python -I "$s\ses3\degerlendir.py" - "$son\*.wav" --ozet "TUR4 son klipler"
