# Protect The Zone - Turkish -> English localization (05.12)

Game: Unity FPS zombie wave defense, dark/gritty tone ("Protect The Zone"). All UI text is hard-coded Turkish in C#.
New API (already written, do not change): `Assets/Script/Dil/Dil.cs`

```csharp
Dil.T("KAYDET")                         // exact Turkish string -> English when English is active, else unchanged
Dil.F("DALGA {0} / {1}", dalga, toplam) // composite format; key is the Turkish format string with {0} {1} ... (format specifiers allowed: {0:0.0})
Dil.Ingilizce                            // bool, only for grammar/layout logic that cannot be expressed with F
```

Translations live in `Assets/Resources/Dil/en_<group>.txt` (UTF-8, no BOM, LF). One line per entry:
`<turkish key><TAB><english>`; escape newline as `\n`, tab as `\t`, backslash as `\\`. Lines starting with `#` are comments.
The key must be the EXACT runtime Turkish string (after C# escape processing; rich-text tags included).
Already covered (do NOT duplicate in your file; just wrap): every line of `en_sahne.txt`, `en_veri.txt`, `en_ayar.txt` in that folder.
Read those three files first. If you need the same key with a DIFFERENT meaning, change the Turkish key slightly in code
instead (e.g. add context) - one key = one translation across the whole game.

## Rules

1. Wrap only player-visible text: TMP / UI text, DuyuruKarti messages, HUD, prompts, cards, menus, floating texts, subtitles.
2. Do NOT wrap/translate: PlayerPrefs keys, scene names, GameObject names used in Find(), animator params, Resources paths,
   enum names, Debug.Log/LogWarning texts, comments, command-line args, sound/event names passed to SesOlayi / OlayKaydi /
   recorder hooks (strings like "boss_soz", "bossses" are parsed by trailer tools), identifiers like `SilahAdı` values used as keys
   (`Kaynaklar.MermiAnahtari(SilahAdı)`), switch/case labels comparing identifiers.
3. Data-driven strings (fields filled in scenes/assets: `asamaAdi`, `duyuru`, `gorevMetni`, `savunmaEtiketi`, `ad`, `bossAdi`,
   `unvan`, `soz`, `SilahAdı`) -> wrap at the DISPLAY point: `Dil.T(asama.asamaAdi)`, `Dil.T((s.SilahAdı ?? "").ToUpperInvariant())`.
   Their entries already exist in en_veri.txt.
4. Interpolated / concatenated strings -> one `Dil.F` call with positional args. `$"DALGA {n}"` -> `Dil.F("DALGA {0}", n)`.
   `"BOMBA DOLU · " + a + " / " + b` -> `Dil.F("BOMBA DOLU  ·  {0} / {1}", a, b)`. Keep spacing/rich text identical in the key.
   Turkish word order / suffixes differ: build the English with its own order in the translation (`"%{0}"` -> `"{0}%"`,
   `"{0} ile at"` -> `"throw with {0}"`). Turkish suffixes attached to variables (`{0}'ı`, `{0}'yi`) disappear in English.
5. `static readonly string[]` tables of Turkish words: keep Turkish in the array, translate at use site (`Dil.T(Adlar[i])`),
   because the language can change at runtime. Same for `const string`.
6. If code compares a displayed text against a Turkish literal (`if (t.text == "DALGA")`), make the logic work in both languages
   (compare against an identifier, or `Dil.T("DALGA")`).
7. Keep English short (UI boxes are sized for Turkish; aim <= Turkish length +15%), same casing style (ALL CAPS stays ALL CAPS,
   Sentence case stays sentence case), same punctuation, keep `·` separators, `...`, rich-text tags, `\n` breaks and `{n}` placeholders.
8. Units: `sn` -> `s`, `dk` -> `min`, `m` stays. Turkish percent `%50` -> `50%`. Ordinals `3.` (Turkish "3rd") -> `3rd`/rewrite.
9. Edit C# files ONLY with the Edit tool (files contain Turkish characters; never PowerShell Set-Content). Write the table with Write.
   New code comments: short, Turkish, one sentence. Do not reformat unrelated code. Do not touch files outside your list.
10. Do not run Unity or builds; the lead compiles in a copy. Make sure every edit compiles (Dil is a global static class, no using needed).

## Glossary (use consistently)

| Turkish | English |
|---|---|
| PROTECT THE ZONE | (unchanged) |
| BÖLGEYİ KORU | HOLD THE ZONE |
| Yankı / YANKI | Echo / ECHO |
| YANKI PROTOKOLÜ | ECHO PROTOCOL |
| Kayıp yankı | Lost echo |
| Rezonans | Resonance |
| Dalga | Wave (son dalga = final wave) |
| Mola (dalga arası) | Break |
| Jeneratör / Trafo | Generator / Transformer |
| Şebeke / ŞEBEKE ÇÖKTÜ | Power grid / GRID DOWN |
| Onar / onarım / onarım kiti | Repair / repair / repair kit |
| Destek (jeneratör desteği) | Support |
| Savunma / savunma noktası / savunma hattı | Defense / defense point / defense line |
| A BÖLGESİ / B BÖLGESİ | ZONE A / ZONE B |
| Bölüm | Chapter |
| Karantina Sokağı / Şehir Merkezi / Kuzey Hattı | Quarantine Street / Downtown / Northern Line |
| Zorluk: KOLAY / ORTA / ZOR / KÂBUS | Difficulty: EASY / MEDIUM / HARD / NIGHTMARE |
| Rütbe / Sicil / Nişan / Rekor | Rank / Service Record / Medal / Best (record) |
| CELLAT / KARANTİNANIN İNFAZCISI | THE EXECUTIONER / ENFORCER OF THE QUARANTINE |
| BÜYÜK TEHDİT | MAJOR THREAT |
| Zombi / Sürü / Parazit / Dev | Zombie / Horde / Parasite / Giant |
| Bombacı asker / Zırhlı polis / Gölge kadın / Balkabağı dev | Bomber soldier / Armored cop / Shadow woman / Pumpkin giant |
| Keleş / Taramalı | AK-47 |
| Pompalı / Magnum / Sniper (dürbünlü) / Balta | Shotgun / Magnum / Sniper / Axe |
| Bomba / el bombası / pişirme | Grenade / grenade / cooking |
| El feneri / fener / pil / KAMAŞTI | Flashlight / flashlight / battery / BLINDED |
| Mermi / şarjör / şarjör değiştir | Ammo / magazine / reload |
| Kutu / mermi kutusu | Crate / ammo crate |
| Varil | Barrel |
| KAFADAN / KATLİAM / SERİ / ÇİFT / ÜÇLÜ | HEADSHOT / MASSACRE / STREAK / DOUBLE / TRIPLE |
| Ağır darbe / sağ tık | Heavy strike / right click |
| Nefes tut / dürbün | Hold breath / scope |
| ZAFER / YENİLGİ / KAZANDIN / KAYBETTİN | VICTORY / DEFEAT / YOU WIN / YOU LOST |
| SON MERMİ | LAST BULLET |
| Görev | Mission |
| Acil ikmal | Emergency resupply |
| OYNA / AYARLAR / NASIL OYNANIR / SİCİL / ÇIKIŞ | PLAY / SETTINGS / HOW TO PLAY / SERVICE RECORD / QUIT |
| GERİ / DEVAM ET / ANA MENÜ / TEKRAR OYNA / DURAKLATILDI | BACK / RESUME / MAIN MENU / PLAY AGAIN / PAUSED |
| HARİTA SEÇ / BÖLÜM SEÇ / YÜKLENİYOR / KİLİTLİ / YAKINDA | SELECT MAP / SELECT CHAPTER / LOADING / LOCKED / COMING SOON |
| KAYDET / KAPAT / SIFIRLA | SAVE / CLOSE / RESET |
| Tuşlar: SOL TIK / SAĞ TIK / ORTA TIK / BOŞLUK | LEFT CLICK / RIGHT CLICK / MIDDLE CLICK / SPACE |
| Eylemler: Fener / İncele / Etkileşim / Bomba / Şarjör / Alarm | Flashlight / Inspect / Interact / Grenade / Reload / Alarm |
| basılı tut | hold |
| Öldürülen düşman / kalan düşman / süre | Kills / enemies left / time |
