using System.Collections;
using TMPro;
using UnityEngine;

public class HitObjectScript : MonoBehaviour
{
    private Rigidbody rb;
    public float noiseOutput;
    public float soundRange;
    public float minForce, maxForce;
    private bool makingNoise = false;
    private GameObject explosion;
    public GameObject myExplosion;
    private bool canExplode;
    private float sound = 0;
    private Coroutine soundCoroutine = null;
    private bool hitByEnemy = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        canExplode = false;
        StartCoroutine(ExplodeTimer());
        rb = GetComponent<Rigidbody>();
        explosion = GameObject.Find("Player").GetComponent<PlayerController>().explosionEffect;
        myExplosion = null;
    }

    // Update is called once per frame
    void Update()
    {
        if(myExplosion != null)
        {
            myExplosion.transform.position = gameObject.transform.position;
            myExplosion.transform.LookAt(GameObject.Find("Player").transform);
            if (myExplosion.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("End"))
            {
                myExplosion = null;
            } 
        } 
    }

    void OnDrawGizmos()
    {
        if (makingNoise)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, soundRange);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        
            // Debug.Log("I got hit");
        Vector3 impulse = collision.impulse;
        if(impulse.magnitude > 3 && canExplode)
        {
            myExplosion = Instantiate(explosion, gameObject.transform.position, Quaternion.identity);
            if(GetComponent<MeshRenderer>() != null){
                myExplosion.transform.localScale *= impulse.magnitude/5 + GetComponent<MeshRenderer>().bounds.size.magnitude/7;
            }
            else
            {
                myExplosion.transform.localScale *= impulse.magnitude/5 + GetComponentInChildren<MeshRenderer>().bounds.size.magnitude/7;
            }
        } 
        
        float force = impulse.magnitude / Time.deltaTime;

        impulse.y = 0;
        Vector2 hImpulse = new Vector2(impulse.x, impulse.z);
        float hForce = hImpulse.magnitude / Time.deltaTime;

        Vector3 collisionPoint = collision.GetContact(0).point;

        rb.AddForceAtPosition(4f * impulse, collisionPoint);
        rb.AddForceAtPosition(1.7f * Vector3.up * hForce, collisionPoint);
        
        if(impulse.magnitude < 2){
                if(AudioManager.Instance) AudioManager.Instance.PlayHitSoftSound(collisionPoint, 0.04f); //not so loud hit goes here
            }
            else if (impulse.magnitude < 3)
            {
                if(AudioManager.Instance) AudioManager.Instance.PlayHitHardSound(collisionPoint, 0.04f); //Loud Hit goes here
            }
            else
            {
                if(AudioManager.Instance) AudioManager.Instance.Explode(collisionPoint, noiseOutput * force / 5000); //Loud Hit goes here
            }
        
        // Debug.Log(force);
        if(force / 100 > minForce && force / 100 < maxForce)
        {
            if(collision.gameObject.tag != "Enemy")
            {
                if(collision.gameObject.tag == "Player")
                {
                    StopCoroutine(HitByEnemy());
                    hitByEnemy = false;
                } else if (collision.gameObject.GetComponent<HitObjectScript>() && hitByEnemy)
                {
                    StartCoroutine(collision.gameObject.GetComponent<HitObjectScript>().HitByEnemy());
                }

                if (!hitByEnemy && AudioManager.Instance && AudioManager.Instance.poolBuilt && AudioManager.Instance.HaveSources())
                {
                    // Debug.Log("I can make noise");
                    sound = noiseOutput * force;
                    StartCoroutine(AlertNearbyEnemies());
                }
            } else {
                StopCoroutine(HitByEnemy());
                StartCoroutine(HitByEnemy());
            }
        }
    }

    private IEnumerator AlertNearbyEnemies()
    {
        // Debug.Log("I am making noise");
        float startTime = Time.time;
        while (Time.time - startTime < 0.25f)
        {
            makingNoise = true;
            // Debug.Log("I am making noise");
            Collider[] enemies = Physics.OverlapSphere(transform.position, soundRange, LayerMask.GetMask("Enemy"));
            if(enemies.Length > 0)
            {
                foreach(Collider enemy in enemies)
                {
                    enemy.GetComponent<EnemyScript>().HearSound(transform.position, sound);
                } 
            }
            yield return new WaitForSeconds(0.05f);
        }
        makingNoise = false;
        // Debug.Log("I am no longer making noise");
    }

    public IEnumerator HitByEnemy()
    {
        hitByEnemy = true;
        yield return new WaitUntil(() => rb.linearVelocity.magnitude < 0.1f);
        hitByEnemy = false;
    }

    IEnumerator ExplodeTimer()
    {
        yield return new WaitForSeconds(3f);
        canExplode = true;
        yield return 0;
    }
}
