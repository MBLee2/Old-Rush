using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public class EnemyManager : MonoBehaviour
{
    public EnemyBehaviorsScriptable enemyBehavior;
    public static EnemyManager instance;

    public List<Vector3> waypointPositions;
    public List<Vector3> spawnPositions;
    public int defaultSpawn = 0;
    private List<GameObject> enemyPool = new List<GameObject>();
    private bool poolMade = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if (!instance)
        {
            instance = this;
        } else
        {
            Destroy(this.gameObject);
        }

    }

    public void ResetEnemies()
    {
        StartCoroutine(CreateEnemies(enemyBehavior.defaultPoolSize));
        GameObject[] waypoints = GameObject.FindGameObjectsWithTag("EnemyWaypoint");
        foreach(GameObject waypoint in waypoints)
        {
            // Debug.Log("waypoint found");
            waypointPositions.Add(waypoint.transform.position);
        }

        GameObject[] spawners = GameObject.FindGameObjectsWithTag("EnemySpawn");
        foreach(GameObject spawn in spawners)
        {
            // Debug.Log("waypoint found");
            spawnPositions.Add(spawn.transform.position);
        }

        InitialSpawn();
    }

    public IEnumerator CreateEnemies(int poolSize)
    {
        for(int i = 0; i < poolSize; i++)
        {
            GameObject enemy = Instantiate(enemyBehavior.enemyPrefab);
            enemy.name = enemyBehavior.enemyPrefab.name + (enemyPool.Count + 1);
            enemy.SetActive(false);
            enemyPool.Add(enemy);
            yield return new WaitForSeconds(0.5f);
        }
        poolMade = true;
    }

    public GameObject RequestEnemy()
    {
        foreach(GameObject enemy in enemyPool)
        {
            if (!enemy.activeInHierarchy)
            {
                enemy.SetActive(true);
                return enemy;
            }
        }

        if(enemyPool.Count < enemyBehavior.maxEnemies)
        {
            GameObject enemy = Instantiate(enemyBehavior.enemyPrefab);
            enemy.name = enemyBehavior.enemyPrefab.name + (enemyPool.Count + 1);
            enemyPool.Add(enemy);
            return enemy;
        } else
        {
            return null;
        }
    }

    public void InitialSpawn()
    {
        StartCoroutine(SpawnEnemies(defaultSpawn));
    }

    public IEnumerator SpawnEnemies(int num)
    {
        yield return new WaitUntil(() => poolMade);
        for(int i = 0; i < num; i++)
        {
            GameObject enemy = RequestEnemy();
            enemy.GetComponent<NavMeshAgent>().Warp(spawnPositions[i % spawnPositions.Count]);
            yield return new WaitForSeconds(0.1f);
        }
    }

    public void DespawnEnemy(GameObject enemy)
    {
        enemy.SetActive(false);
    }
}
