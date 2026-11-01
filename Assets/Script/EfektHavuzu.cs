using System.Collections.Generic;
using UnityEngine;

// kan ve iz efektleri havuzdan, sürekli Instantiate/Destroy olmasın
public static class EfektHavuzu
{
    static readonly Dictionary<ParticleSystem, Queue<ParticleSystem>> havuzlar =
        new Dictionary<ParticleSystem, Queue<ParticleSystem>>();

    public static void Oynat(ParticleSystem prefab, Vector3 konum, Quaternion donus, float sure, Transform ebeveyn = null)
    {
        if (prefab == null) return;

        if (!havuzlar.TryGetValue(prefab, out Queue<ParticleSystem> kuyruk))
        {
            kuyruk = new Queue<ParticleSystem>();
            havuzlar[prefab] = kuyruk;
        }

        ParticleSystem efekt = null;
        while (kuyruk.Count > 0 && efekt == null)
        {
            efekt = kuyruk.Dequeue();
        }

        bool yeni = false;
        if (efekt == null)
        {
            efekt = Object.Instantiate(prefab);
            efekt.gameObject.AddComponent<HavuzluEfekt>().Hazirla(prefab);
            yeni = true;
        }

        if (ebeveyn != null)
        {
            if (yeni) YerelUzayaAl(efekt);
            efekt.transform.SetParent(ebeveyn, true);
        }
        else if (efekt.transform.parent != null)
        {
            efekt.transform.SetParent(null, true);
        }

        efekt.transform.SetPositionAndRotation(konum, donus);
        efekt.gameObject.SetActive(true);
        efekt.Clear(true);
        efekt.Play(true);
        efekt.GetComponent<HavuzluEfekt>().Baslat(sure);
    }

    static void YerelUzayaAl(ParticleSystem efekt)
    {
        foreach (ParticleSystem ps in efekt.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
        }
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
