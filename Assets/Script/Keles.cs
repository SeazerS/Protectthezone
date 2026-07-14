using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Keles : MonoBehaviour
{
    public bool atesEdebilirMi;
    private float ıcerideAtesSıklıgı;
    public float dısarıdaAtesSıklıgı;
    public int menzil;
    public Camera benimCam;
    public ParticleSystem AtesParticle;


    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı)
        {
            AtesEt();
            ıcerideAtesSıklıgı = Time.time + dısarıdaAtesSıklıgı;

        }
    }

    void AtesEt()
    {

        AtesParticle.Play();

        RaycastHit hit; 
        if (Physics.Raycast(benimCam.transform.position,benimCam.transform.forward,out hit,menzil))
        {
            Debug.Log("Vurulan Nesne: " + hit.transform.name);
        }
    }
}
