using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    AudioSource Normal;
    AudioSource Death;

    void Start()
    {
        AudioSource[] audioSources = GetComponents<AudioSource>();
        Normal = audioSources[1];
        Death = audioSources[0];
    }

    public void PlayNormal()
    {
        Normal.Play();
    }
    
    public void PlayDeath()
    {
        Death.Play();
    }

    public void StopNormal()
    {
        Normal.Stop();
    }
}
