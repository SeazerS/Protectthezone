using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// zombiler aynı en kısa yoldan tek sıra geliyordu: en kısa yol yola dik kaydırılıp her zombiye kendi şeridi veriliyor
public static class ZombiYolu
{
    const float Adim = 12f, SonBirlesme = 12f;
    static readonly NavMeshPath yol = new NavMeshPath(), deneme = new NavMeshPath();

    public static void Kur(Vector3 bas, Vector3 hedef, float kayma, List<Vector3> cikti)
    {
        cikti.Clear();
        if (Mathf.Abs(kayma) < 0.05f) return;
        if (!NavMesh.CalculatePath(bas, hedef, NavMesh.AllAreas, yol) || yol.status != NavMeshPathStatus.PathComplete) return;
        Vector3[] k = yol.corners;
        if (k.Length < 2) return;
        float toplam = 0f;
        for (int i = 0; i + 1 < k.Length; i++) toplam += Vector3.Distance(k[i], k[i + 1]);
        // hedefe yaklaşınca herkes aynı noktaya birleşir
        float son = toplam - SonBirlesme;
        if (son < Adim * 0.5f) return;

        float gidilen = 0f, sonraki = Adim * 0.6f;
        Vector3 onceki = bas;
        for (int i = 0; i + 1 < k.Length; i++)
        {
            Vector3 a = k[i], b = k[i + 1];
            float boy = Vector3.Distance(a, b);
            if (boy < 0.01f) continue;
            Vector3 yon = (b - a) / boy;
            Vector3 dik = Vector3.Cross(Vector3.up, yon);
            while (sonraki <= gidilen + boy && sonraki < son)
            {
                Vector3 p = a + yon * (sonraki - gidilen) + dik * kayma;
                // yola dik kayan nokta duvarsa en yakın yürünebilir yere (kaldırım kenarı) çekilir
                if (NavMesh.SamplePosition(p, out NavMeshHit h, Mathf.Abs(kayma) + 0.6f, NavMesh.AllAreas) && Uygun(onceki, h.position))
                {
                    cikti.Add(h.position);
                    onceki = h.position;
                }
                sonraki += Adim;
            }
            gidilen += boy;
        }
    }

    // ara nokta dolambaçlı bir yere düşmesin (avlu, başka sokak)
    static bool Uygun(Vector3 onceki, Vector3 aday)
    {
        if (!NavMesh.CalculatePath(onceki, aday, NavMesh.AllAreas, deneme) || deneme.status != NavMeshPathStatus.PathComplete) return false;
        float boy = 0f;
        Vector3[] c = deneme.corners;
        for (int i = 0; i + 1 < c.Length; i++) boy += Vector3.Distance(c[i], c[i + 1]);
        return boy < Vector3.Distance(onceki, aday) * 1.6f + 2f;
    }
}
