using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public AudioSource Error;
    AudioSource Death;

    // sahnedeki asıl AudioManager; zombilerde de bu bileşen var ama Error sesleri boş
    public static AudioManager Ana { get; private set; }

    void Awake()
    {
        if (Error != null) Ana = this;
    }

    void OnDestroy()
    {
        if (Ana == this) Ana = null;
    }

    void Start()
    {
        Death = GetComponent<AudioSource>();
    }

    public void ErrorSound()
    {
        // 23.11 akşam: sahnedeki "error input" mp3'ü atari sesiydi; kütüphanedeki boş tetik tıkı (duraklatma / menüde de duyulur)
        var k = SesKutuphanesi.Al();
        if (k != null && k.hataSesi != null) { SesCalar.Arayuz(k.hataSesi, 0.6f, Random.Range(0.97f, 1.03f)); return; }
        if (Error != null) Error.Play();
    }

    public void PlayDeath()
    {
        if (Death != null) Death.Play();
    }
}
