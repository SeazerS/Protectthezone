using UnityEngine;

// 02.12 kış: Şehir ortam malzemelerinin karlı kopyaları (Oyun > Sehir Haritasi > Kis malzemelerini kur üretir).
// YagmurluHava kış modunda sahnedeki çizicilerde kaynağı karlısıyla değiştirir; gizlenenler (yerdeki yaprak yamaları) kapanır
public class KisMalzemeleri : ScriptableObject
{
    public Material[] kaynak = new Material[0];
    public Material[] karli = new Material[0];
    [Tooltip("Kista kapanan malzemeler (yerdeki yaprak yamalari).")]
    public Material[] gizle = new Material[0];
    [Tooltip("Malzemesi degisen kok nesneler (oyuncu, silah, kovan, zombi haric).")]
    public string[] kokler = new string[0];
    [Tooltip("Kar orusu gurultusu (R buyuk leke, G ince doku).")]
    public Texture2D gurultu;

    public static KisMalzemeleri Al() => Resources.Load<KisMalzemeleri>("Kis/KisMalzemeleri");
}
