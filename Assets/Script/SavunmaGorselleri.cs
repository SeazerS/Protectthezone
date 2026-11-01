using UnityEngine;

// savunma işaretlerinin görselleri (Resources)
[CreateAssetMenu(fileName = "SavunmaGorselleri", menuName = "Oyun/Savunma Gorselleri")]
public class SavunmaGorselleri : ScriptableObject
{
    [Header("HUD")]
    public Sprite ikon;
    public Sprite rozet;
    public Sprite rozetCerceve;
    public Sprite ok;
    public Sprite uc;

    [Header("Dunya")]
    [Tooltip("Govdenin etrafina, yere serilen sari-siyah tehlike seridi (saydam).")]
    public Material zeminMalzemesi;
    [Tooltip("Doner lambanin govdesi (koyu metal).")]
    public Material lambaGovdeMalzemesi;
    [Tooltip("Doner lambanin cami (Unlit; rengi kodla verilir, bloom'la parlar).")]
    public Material lambaCamMalzemesi;

    static SavunmaGorselleri yuklu;

    public static SavunmaGorselleri Al()
    {
        if (yuklu == null) yuklu = Resources.Load<SavunmaGorselleri>("SavunmaGorselleri");
        return yuklu;
    }
}
