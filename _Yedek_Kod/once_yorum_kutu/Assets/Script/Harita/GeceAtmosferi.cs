using UnityEngine;
using UnityEngine.Rendering;

// Karantina Sokagi: gece post-processing katmani. Agirligi GeceGunduzSistemi'nin gece agirligini izler:
// gece pozlama biraz artar, renkler soguyup solar (gozun karanliga alismasi gibi) - sahne oynanabilir kalir.
[RequireComponent(typeof(Volume))]
public class GeceAtmosferi : MonoBehaviour
{
    Volume hacim;
    GeceGunduzSistemi gun;

    void Start()
    {
        hacim = GetComponent<Volume>();
        gun = FindObjectOfType<GeceGunduzSistemi>();
    }

    void Update()
    {
        if (gun != null) hacim.weight = gun.GeceAgirligi;
    }
}
