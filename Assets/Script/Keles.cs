using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Keles : MonoBehaviour
{
    [Header("Silah Özellikleri")]
    public bool atesEdebilirMi;
    private float ıcerideAtesSıklıgı;
    public float dısarıdaAtesSıklıgı;
    public int menzil;

    public Camera benimCam;

    [Header("Ses Efekctleri")]
    public AudioSource silahSesi;
    public AudioSource sarjorSesi;

    [Header("Particle Efekctler")]
    public ParticleSystem KanEfekct;
    public ParticleSystem Mermiİzi;
    public ParticleSystem AtesParticle;

    [Header("Şarjor")]
    public int toplamMermi;
    public int kalanMermi;
    public int sarjorMermi;
    public int eksikMermi;
    public TextMeshProUGUI ToplamMermi;
    public TextMeshProUGUI KalanMermi;

    [Header("Animasyon")]
    public Animator Animatorum;


    void Start()
    {
        KalanMermi.text = kalanMermi.ToString();
        sarjorMermi = kalanMermi;
        ToplamMermi.text = toplamMermi.ToString();

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı)
        {
            if(kalanMermi != 0 && sarjorMermi != 0 && toplamMermi != 0)
            {

                AtesEt();

                KalanMermi.text = kalanMermi.ToString();
                ToplamMermi.text = toplamMermi.ToString();

                ıcerideAtesSıklıgı = Time.time + dısarıdaAtesSıklıgı;
            }       
        }

        if (Input.GetKey(KeyCode.R) && kalanMermi < sarjorMermi)
        {
           StartCoroutine(bekle());
        }
    }

    IEnumerator bekle()
    {
        Animatorum.Play("Sarjor");

        yield return new WaitForSeconds(1f);

        eksikMermi = sarjorMermi - kalanMermi;

        toplamMermi -= eksikMermi;
        kalanMermi += eksikMermi;

        ToplamMermi.text = toplamMermi.ToString();
        KalanMermi.text = kalanMermi.ToString();
    }

    public void SarjorSound()
    {
        if (!sarjorSesi.isPlaying)
        {
            sarjorSesi.Play();
        }
    }

    public void AtesEt()
    {

        AtesParticle.Play();
        silahSesi.Play();
        Animatorum.Play("Tepme");

        kalanMermi--;

        RaycastHit hit; 

        if (Physics.Raycast(benimCam.transform.position,benimCam.transform.forward,out hit,menzil))
        {
            
            if(hit.transform.CompareTag("Dusman"))
            {
                Instantiate(KanEfekct, hit.point, Quaternion.LookRotation(hit.normal));
            }
            else if (hit.transform.CompareTag("DevrilenObje"))
            {
                Rigidbody rb = hit.transform.GetComponent<Rigidbody>();
                rb.AddForce(-hit.normal * 2f, ForceMode.Impulse);
                Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
            }
            else
            {
                Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
            }

        }
    }
}
