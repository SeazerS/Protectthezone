using UnityEngine;
using UnityEngine.Rendering;

// gece efektleri, gece ağırlığına göre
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
