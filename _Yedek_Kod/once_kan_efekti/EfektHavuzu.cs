using System.Collections.Generic;
using UnityEngine;

// Kan ve mermi izi gibi cok sik olusan kisa efektler icin havuz. Eskiden her
// isabette Instantiate + Destroy yapiliyordu - taramali ve pompali (6 sacma)
// ile saniyede onlarca obje olusup siliniyor, cop toplayiciyi yoruyordu.
public static class EfektHavuzu
{
    static readonly Dictionary<ParticleSystem, Queue<ParticleSystem>> havuzlar =
        new Dictionary<ParticleSystem, Queue<ParticleSystem>>();

    public static void Oynat(ParticleSystem prefab, Vector3 konum, Quaternion donus, float sure)
    {
        if (prefab == null) return;

        if (!havuzlar.TryGetValue(prefab, out Queue<ParticleSystem> kuyruk))
        {
            kuyruk = new Queue<ParticleSystem>();
            havuzlar[prefab] = kuyruk;
        }

        ParticleSystem efekt = null;
        // Sahne yeniden yuklendiginde (ya da prefab kendini yok ettiyse)
        // kuyruktaki objeler silinmis olabilir - onlari atla.
        while (kuyruk.Count > 0 && efekt == null)
        {
            efekt = kuyruk.Dequeue();
        }

        if (efekt == null)
        {
            efekt = Object.Instantiate(prefab);
            efekt.gameObject.AddComponent<HavuzluEfekt>().Hazirla(prefab);
        }

        efekt.transform.SetPositionAndRotation(konum, donus);
        efekt.gameObject.SetActive(true);
        efekt.Clear(true);
        efekt.Play(true);
        efekt.GetComponent<HavuzluEfekt>().Baslat(sure);
    }

    internal static void IadeEt(ParticleSystem prefab, ParticleSystem efekt)
    {
        efekt.gameObject.SetActive(false);
        if (havuzlar.TryGetValue(prefab, out Queue<ParticleSystem> kuyruk))
        {
            kuyruk.Enqueue(efekt);
        }
    }
}
