using System.Collections.Generic;
using UnityEngine;

// haritadan düşen oyuncuyu son sağlam yere geri koy
[RequireComponent(typeof(CharacterController))]
public class DusmeKorumasi : MonoBehaviour
{
    [Tooltip("Oyuncu bu yukseklikten asagi inerse dusmus sayilir (haritalarin zemini ~0).")]
    public float dusmeYuksekligi = -10f;
    [Tooltip("Geri konacak yer: dusmeden en az bu kadar saniye onceki saglam zemin (kenara kosarken ayni kenara geri konmasin).")]
    public float geriSaniye = 3f;
    [Tooltip("Saglam zemin kaydi araligi (sn).")]
    public float kayitAraligi = 0.5f;

    CharacterController cc;
    Vector3 baslangic;
    float sonrakiKayit;
    readonly Queue<(float zaman, Vector3 yer)> kayitlar = new Queue<(float, Vector3)>();

    void Start()
    {
        cc = GetComponent<CharacterController>();
        baslangic = transform.position;
    }

    void LateUpdate()
    {
        if (transform.position.y < dusmeYuksekligi)
        {
            GeriKoy();
            return;
        }
        if (!cc.isGrounded || Time.time < sonrakiKayit) return;
        sonrakiKayit = Time.time + kayitAraligi;
        kayitlar.Enqueue((Time.time, transform.position));
        while (kayitlar.Count > 0 && kayitlar.Peek().zaman < Time.time - geriSaniye * 4f) kayitlar.Dequeue();
    }

    void GeriKoy()
    {
        Vector3 hedef = baslangic;
        bool bulundu = false;
        foreach (var k in kayitlar)
        {
            if (k.zaman <= Time.time - geriSaniye) { hedef = k.yer; bulundu = true; }
            else if (!bulundu) { hedef = k.yer; bulundu = true; break; }
        }
        cc.enabled = false;
        transform.position = hedef + Vector3.up * 0.1f;
        cc.enabled = true;
        kayitlar.Clear();
        sonrakiKayit = Time.time + kayitAraligi;
        Debug.LogWarning("[DusmeKorumasi] Oyuncu haritanin altina dustu, son saglam zemine geri konuldu: " + hedef);
    }
}
