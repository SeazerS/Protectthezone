using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// GECICI (sadece kopyada): zombi prefablarindaki ses kaynaklari + giris muzigi yukleniyor mu
public static class GirisSesBilgi
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var klip = Resources.Load<AudioClip>("Giris/giris_muzik");
        sb.AppendLine("Resources.Load Giris/giris_muzik: " + (klip != null
            ? $"tamam, sure={klip.length:F2}s kanal={klip.channels} frekans={klip.frequency} ornek={klip.samples} yukleme={klip.loadType} onyukleme={klip.preloadAudioData}"
            : "NULL"));
        var kutuphane = Resources.Load<SesKutuphanesi>("SesKutuphanesi");
        sb.AppendLine("SesKutuphanesi: " + (kutuphane != null ? "var, muzikGrubu=" + (kutuphane.muzikGrubu != null ? kutuphane.muzikGrubu.name : "YOK") + " efektGrubu=" + (kutuphane.efektGrubu != null ? kutuphane.efektGrubu.name : "YOK") : "NULL"));
        foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(g);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (pf == null) continue;
            sb.AppendLine(pf.name);
            foreach (var s in pf.GetComponentsInChildren<AudioSource>(true))
                sb.AppendLine($"   {s.gameObject.name}: klip={(s.clip != null ? s.clip.name + " " + s.clip.length.ToString("F1") + "s" : "-")} loop={s.loop} onAwake={s.playOnAwake} ses={s.volume:F2} 3B={s.spatialBlend:F2} min={s.minDistance} max={s.maxDistance} rolloff={s.rolloffMode} miks={(s.outputAudioMixerGroup != null ? s.outputAudioMixerGroup.name : "-")}");
        }
        File.WriteAllText("X:/giris/ses_bilgi.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
