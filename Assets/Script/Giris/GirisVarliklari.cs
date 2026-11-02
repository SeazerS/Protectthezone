using UnityEngine;

// giriş sahnesinin efekt prefabları (Resources/Giris)
[CreateAssetMenu(fileName = "GirisVarliklari", menuName = "Oyun/Giris Varliklari")]
public class GirisVarliklari : ScriptableObject
{
    [Tooltip("Patlama (bombanin patlamasi; sok dalgasi kubbesi giriste kapatilir).")]
    public GameObject patlama;
    [Tooltip("Yanan araba (Prefab/Ates/Ates_Arac).")]
    public GameObject buyukAlev;
    [Tooltip("Patlamanin biraktigi zemin atesi (Prefab/Ates/Ates_Zemin).")]
    public GameObject ortaAlev;
    [Tooltip("Kucuk ates; fisekte kirmiziya boyanir (Prefab/Ates/Ates_Kucuk).")]
    public GameObject kucukAlev;
    [Tooltip("Jenerator / elektrik kivilcimi.")]
    public GameObject kivilcim;

    static GirisVarliklari yuklu;

    public static GirisVarliklari Al()
    {
        if (yuklu == null) yuklu = Resources.Load<GirisVarliklari>("Giris/GirisVarliklari");
        return yuklu;
    }
}
