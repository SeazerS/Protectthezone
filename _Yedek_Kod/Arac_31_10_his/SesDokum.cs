using System.IO;
using UnityEditor;
using UnityEngine;

// GECICI (sadece kopyada): mp3/wav kliplerini cozulmus 16 bit mono wav olarak X:/ses'e yazar (zarf analizi icin)
public static class SesDokum
{
    static readonly string[] Yollar =
    {
        "Assets/Audio/Weapons/u_azd0z4ksl5-kar98_rechamber-506178.mp3",
        "Assets/Audio/Weapons/pompali.mp3",
        "Assets/Audio/Weapons/dragon-studio-gun-reload-2-511308.mp3",
        "Assets/Audio/Weapons/dragon-studio-gun-reload-504026.mp3",
        "Assets/Audio/Weapons/freesounds-4u-gun-reload-2-395177.mp3",
        "Assets/Audio/Weapons/ElevenLabs_Single_rifle_shot_echoing_in_an_indoor_shooting_range.mp3",
        "Assets/Audio/Weapons/Hand Gun 3.wav",
        "Assets/Audio/Weapons/MagnumSes.wav",
        "Assets/Audio/Other/MermiBitis.wav",
        "Assets/Audio/Uretilen/ui_uzerine.wav",
        "Assets/Audio/Uretilen/fener_ac.wav",
        "Assets/Audio/Uretilen/silah_degistir.wav",
    };

    public static void Calistir()
    {
        Directory.CreateDirectory("X:/ses");
        foreach (var yol in Yollar)
        {
            var k = AssetDatabase.LoadAssetAtPath<AudioClip>(yol);
            if (k == null) { File.AppendAllText("X:/ses/log.txt", "YOK " + yol + "\n"); continue; }
            k.LoadAudioData();
            var veri = new float[k.samples * k.channels];
            bool ok = k.GetData(veri, 0);
            int n = k.samples;
            var mono = new short[n];
            for (int i = 0; i < n; i++)
            {
                float s = 0f;
                for (int c = 0; c < k.channels; c++) s += veri[i * k.channels + c];
                mono[i] = (short)Mathf.Clamp(s / k.channels * 32767f, -32768f, 32767f);
            }
            string ad = Path.GetFileNameWithoutExtension(yol).Replace(' ', '_');
            YazWav("X:/ses/" + ad + ".wav", mono, k.frequency);
            File.AppendAllText("X:/ses/log.txt", $"{ad}: ok {ok} {k.length:F3}s {k.frequency}Hz {k.channels}ch\n");
        }
        EditorApplication.Exit(0);
    }

    static void YazWav(string yol, short[] v, int hz)
    {
        using var w = new BinaryWriter(File.Create(yol));
        w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + v.Length * 2);
        w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16);
        w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(v.Length * 2);
        foreach (var s in v) w.Write(s);
    }
}
