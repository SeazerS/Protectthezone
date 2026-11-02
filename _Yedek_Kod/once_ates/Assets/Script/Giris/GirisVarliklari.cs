using UnityEngine;

// giriş sahnesinin efekt prefabları (Resources/Giris)
[CreateAssetMenu(fileName = "GirisVarliklari", menuName = "Oyun/Giris Varliklari")]
public class GirisVarliklari : ScriptableObject
{
    [Tooltip("Patlama (bombanin patlamasi; sok dalgasi kubbesi giriste kapatilir).")]
    public GameObject patlama;
    public GameObject buyukAlev;
    public GameObject ortaAlev;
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
