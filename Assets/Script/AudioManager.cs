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
        if (Error != null) Error.Play();
    }

    public void PlayDeath()
    {
        if (Death != null) Death.Play();
    }
}
