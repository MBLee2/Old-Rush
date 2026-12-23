using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyBehaviorsScriptable", menuName = "Scriptable Objects/EnemyBehaviorsScriptable")]
public class EnemyBehaviorsScriptable : ScriptableObject
{
    [Header("Spawning")]
    public GameObject enemyPrefab;
    public int defaultPoolSize;
    public int maxEnemies;

    [Header("Sight")]
    public float sightRadius;
    public float sightWidth;
    public Vector3 sightOffset;
    
    [Header("Patrol")]
    // public List<Vector3> waypointPositions;
    public float patrolSpeed;
    public float patrolTurn;

    [Header("Chase")]
    public float chaseSpeed;
    public float chaseTurn;
    public float catchTime;
    public float catchRadius;

    [Header("Escort")]
    public float escortSpeed;
    public float escortTurn;

}
