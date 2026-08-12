using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public AudioSource Error;
    AudioSource Death;

    void Start()
    {      
        Death = GetComponent<AudioSource>();
    }

    public void ErrorSound()
    {
        Error.Play();
    }
    
    public void PlayDeath()
    {
        Death.Play();
    }
}
