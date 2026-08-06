using UnityEngine;
using UnityEngine.AI;

public class Dusman : MonoBehaviour
{
    Animator animator;
    NavMeshAgent dusman;
    GameObject hedef;
    GameManager gameManager;
    CharacterController characterController;

    float heal = 100;
    float dusmanPower;

    // Start is called before the first frame update
    void Start()
    {
        dusmanPower = 0.1f;
        dusman = gameObject.GetComponent<NavMeshAgent>();
        gameManager = GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();
        animator = gameObject.GetComponent<Animator>();
        characterController = gameObject.GetComponent<CharacterController>();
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
        animator.SetTrigger("Death");
        characterController.enabled = false;
        dusman.enabled = false;
        gameManager.EnemyCounterUpdate();
        Destroy(gameObject, 4f);
    }

    private void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("Hedef"))
        {
            Debug.Log("DOKUNDUM");
            gameManager.AttackHealtBar(dusmanPower);
            Death();
        }
    }
}
