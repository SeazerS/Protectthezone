using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        if (!PlayerPrefs.HasKey("Oyunbasladımı"))
        {
            PlayerPrefs.SetInt("Taramali_Mermi", 120);
            PlayerPrefs.SetInt("Pompali_Mermi", 30);
            PlayerPrefs.SetInt("Magnum_Mermi", 28);
            PlayerPrefs.SetInt("Sniper_Mermi", 20);

            PlayerPrefs.SetInt("Oyunbasladımı", 1);
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
