using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class Dusman : MonoBehaviour
{
    NavMeshAgent dusman;
    GameObject hedef;
    GameManager gameManager;

     float heal = 100;
     float dusmanPower;

    // Start is called before the first frame update
    void Start()
    {
        dusmanPower = 0.1f;
        dusman = gameObject.GetComponent<NavMeshAgent>();
        gameManager = GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();
    }

    public void DusmanBelirtec(GameObject obj)
    {
        hedef = obj;
    }

    // Update is called once per frame
    void Update()
    {
        dusman.SetDestination(hedef.transform.position);
    }

    public void EnemyHeal(float sılahGucu)
    {
        heal -= sılahGucu;

        if (heal <= 0)
        {
            Death();
        }
    }

    public void Death()
    {
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {

        if(other.CompareTag("Hedef"))
        {
            Debug.Log("DOKUNDUM");
            gameManager.AttackHealtBar(dusmanPower);
            Death();
        }




    }

}
