using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class KeyScript : MonoBehaviour
{
    public string type;
    public string color;
    [SerializeField] private ParticleSystem system;
    [SerializeField] List<Vector3> spawnPositions = new List<Vector3>();
    private bool UIupdated = false;
    private float dir;
    private float speed;

    void Start()
    {
        dir = 1;
        speed = 0;
        GameObject[] keySpawns = GameObject.FindGameObjectsWithTag("KeySpawn");
        foreach(GameObject spawn in keySpawns)
        {
            SafeZoneScript safezone = spawn.GetComponentInParent<SafeZoneScript>();
            if (safezone)
            {
                // Debug.Log("Theres a safe or staff zone here");
                if((type == "Staff Key" && safezone.keyType.GetComponent<KeyScript>().type == "Bathroom Key")
                        || type == "Master Key" && safezone.keyType.GetComponent<KeyScript>().type == "Staff Key")
                {
                    spawnPositions.Add(spawn.transform.position);
                }
            } else if(type == "Bathroom Key")
            {
                spawnPositions.Add(spawn.transform.position);
            }
        }

        if(spawnPositions.Count > 0) {
            transform.position = spawnPositions[Random.Range(0, spawnPositions.Count)];
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == "Player")
        {
            StartCoroutine(DestroyThisKey());
        }
    }

    private IEnumerator DestroyThisKey()
    {
        KeyManager.Instance.GivePlayerKey(type);
        if (UIManager.Instance)
        {
            UIManager.Instance.KeyFound(type, KeyManager.Instance.keyTypeColors[type]);
            UIManager.Instance.UpdateTaskText();
        } 
        if(AudioManager.Instance) AudioManager.Instance.PlayKeyGrab();

        system.Play();
        GetComponent<Collider>().enabled = false;
        foreach(MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>())
        {
            mesh.enabled = false;
        }

        yield return new WaitForSeconds(system.main.startLifetime.constantMax);
        KeyManager.Instance.DespawnKey(this.gameObject);
    }

    void Update()
    {
        if(Mathf.Abs(speed) >= 0.5f)
        {
            dir *= -1;
        }
        speed += dir * 0.05f;
        gameObject.transform.Translate(0,speed*Time.deltaTime, 0); 
    }
}
