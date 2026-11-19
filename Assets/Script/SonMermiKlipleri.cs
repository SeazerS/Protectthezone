using UnityEngine;

// son mermi kamerasının ölüm klipleri (Resources/Zafer/SonMermiKlipleri.asset): vuruş yerine / yönüne göre seçilir
public class SonMermiKlipleri : ScriptableObject
{
    [Tooltip("Zombilerin animatöründeki ölüm klibi (sendeler, geriye düşer). Bunu kullanan zombilerde değiştirilir.")]
    public AnimationClip olumGeri;
    [Tooltip("Dizlerinin üstüne çöküp yüzüstü öne düşer (bacaktan / arkadan vuruş).")]
    public AnimationClip olumOne;
}
