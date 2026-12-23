using System.Collections;
using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public enum EnemyBehaviors{ None, Idle, Chasing, Pursuing, Patrolling, Escorting, Hit };

public class EnemyScript : MonoBehaviour
{
    private GameObject playerObject;

    private NavMeshAgent agent;
    private Rigidbody rb;

    private bool chaseSet; //Bool to keep track of if the enemy is chasing player for game manager

    // [Header("Sight")]
    // [SerializeField] private float lookRadius;
    // [SerializeField] private float lookAngle;
    // [SerializeField] private Vector3 lookOffset;

    public EnemyBehaviorsScriptable behavior;
    // private EnemyBehaviors currBehavior;

    private bool detectSomething;
    public EnemyBehaviors currBehavior = EnemyBehaviors.None;
    private EnemyBehaviors preHitBehavior = EnemyBehaviors.None;
    private Coroutine moveCoroutine;
    private Coroutine catchCoroutine;
    private Vector3 currTarget;
    private Vector3 rayHitPos;
    private float catchingTimer;
    public float remainingDistance;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();

        playerObject = GameObject.FindGameObjectWithTag("Player");

        currTarget = transform.position;

        StartCoroutine(WaitToMove());

    }

    private IEnumerator WaitToMove()
    {
        if (GameManager.Instance)
        {
            yield return new WaitUntil(() => GameManager.Instance.state == GameManager.GameState.Game);
        }
        moveCoroutine = StartCoroutine(DefaultDelay());
        catchCoroutine = StartCoroutine(ConfirmCatch());
        yield return null;

        agent.enabled = false;
        rb.useGravity = true;
        rb.isKinematic = false;

        yield return new WaitForFixedUpdate();
        yield return new WaitUntil(() => rb.linearVelocity.magnitude < 0.5f);
        rb.useGravity = false;
        rb.isKinematic = true;

        agent.enabled = true;
        agent.Warp(transform.position);

        currBehavior = EnemyBehaviors.Idle;
        StartCoroutine(CheckCurrentPath());
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if(GameManager.Instance && agent.isActiveAndEnabled)
        {
            if(GameManager.Instance.state == GameManager.GameState.Game &&
            currBehavior != EnemyBehaviors.Hit && currBehavior != EnemyBehaviors.None && currBehavior != EnemyBehaviors.Escorting)
            {
                if (SeePlayer())
                {
                    if(currBehavior != EnemyBehaviors.Chasing)
                    {
                        StartChase();
                    }
                } else if(currBehavior == EnemyBehaviors.Chasing && playerObject)
                {
                    StartPursuit(playerObject.transform.position);
                }

                if(Vector3.Distance(currTarget, transform.position) < 1.5f && (currBehavior == EnemyBehaviors.Pursuing || currBehavior == EnemyBehaviors.Idle))
                {
                    StartPatrol();
                }
            }

            if(GameManager.Instance.state == GameManager.GameState.Caught && 
                currBehavior != EnemyBehaviors.Patrolling && currBehavior != EnemyBehaviors.Escorting)
            {
                StartPatrol();
            }
        }
    }

    private IEnumerator CheckCurrentPath()
    {
        while (true)
        {
            if(GameManager.Instance && agent.isActiveAndEnabled)
            {
                if(GameManager.Instance.state == GameManager.GameState.Game &&
                currBehavior != EnemyBehaviors.Hit && currBehavior != EnemyBehaviors.None && currBehavior != EnemyBehaviors.Escorting)
                {
                    if (!PathReachable(currTarget))
                    {
                        StartPatrol();
                    }
                }
                remainingDistance = Vector3.Distance(currTarget, transform.position);
            }
            yield return new WaitForSeconds(1f);
        }
    }

    void OnDrawGizmos()
    {
        Vector3 offset = Vector3.up * behavior.sightOffset.y + transform.forward * behavior.sightOffset.z + transform.right * behavior.sightOffset.x;
        if (currBehavior == EnemyBehaviors.Chasing || currBehavior == EnemyBehaviors.Pursuing)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawLine(transform.position + offset, currTarget);
        }

        if(currBehavior == EnemyBehaviors.Patrolling)
        {
            Gizmos.color = Color.cyan;
        } else if(currBehavior == EnemyBehaviors.Pursuing)
        {
            Gizmos.color = Color.orange;
        } else if(currBehavior == EnemyBehaviors.Chasing)
        {
            Gizmos.color = Color.red;
        }

        Gizmos.DrawWireSphere(transform.position, behavior.sightRadius);

        float currDirAng = transform.eulerAngles.y;
        Vector3 leftBoundDir = new Vector3(Mathf.Sin(Mathf.Deg2Rad * (currDirAng + behavior.sightWidth)), 0, Mathf.Cos(Mathf.Deg2Rad * (currDirAng + behavior.sightWidth)));
        Vector3 rightBoundDir = new Vector3(Mathf.Sin(Mathf.Deg2Rad * (currDirAng - behavior.sightWidth)), 0, Mathf.Cos(Mathf.Deg2Rad * (currDirAng - behavior.sightWidth)));
        
        Gizmos.DrawLine(transform.position + offset, transform.position + (behavior.sightRadius * leftBoundDir));
        Gizmos.DrawLine(transform.position + offset, transform.position + (behavior.sightRadius * rightBoundDir));
    }

    private bool SeePlayer()
    {
        if(currBehavior != EnemyBehaviors.None)
        {
            Collider[] inLookRange = Physics.OverlapSphere(transform.position, behavior.sightRadius, LayerMask.GetMask("Player"));
            if(inLookRange.Length > 0)
            {
                Vector3 offset = Vector3.up * behavior.sightOffset.y + transform.forward * behavior.sightOffset.z + transform.right * behavior.sightOffset.x;
                Collider playerCollider = inLookRange[0];
                Vector3 playerPosition = playerCollider.ClosestPoint(transform.position);
                float ang2Player = Vector3.Angle(transform.forward, new Vector3(playerPosition.x - transform.position.x, 0, playerPosition.z - transform.position.z));
                if(ang2Player <= behavior.sightWidth)
                {
                    Ray ray = new Ray(transform.position + offset, playerPosition - (transform.position + offset));
                    RaycastHit hit;

                    if(Physics.Raycast(ray, out hit, behavior.sightRadius))
                    {
                        if (hit.collider)
                        {
                            detectSomething = hit.collider.gameObject.tag == "Player" ? true : detectSomething;
                            rayHitPos = hit.point;
                            return hit.collider.gameObject.tag == "Player";
                        }
                    }

                }
            }
        }
        return false;
    }

    public void HearSound(Vector3 source, float noiseInput)
    {
        if (currBehavior == EnemyBehaviors.Patrolling || currBehavior == EnemyBehaviors.Pursuing)
        {
            Vector3 direction = source - transform.position;
            RaycastHit[] hits = Physics.RaycastAll(transform.position, direction, direction.magnitude, LayerMask.GetMask("Environment"));
            // Debug.Log("Something went off");
            if(noiseInput / (direction.magnitude * Mathf.Pow(1.5f, hits.Length)) > 1f)
            {
                // Debug.Log("I hear that");
                if (UIManager.Instance && currBehavior != EnemyBehaviors.Pursuing)
                {
                    if(Vector3.Distance(source, playerObject.transform.position) < 1.5f * playerObject.GetComponent<Collider>().bounds.extents.x)
                    {
                        UIManager.Instance.EnemyHearPlayer();
                    } else
                    {
                        UIManager.Instance.EnemyHear();
                    }
                }
                StartPursuit(source);
            }
        }
    }

    bool PathReachable(Vector3 target)
    {
        NavMeshPath path = new NavMeshPath();
        if(agent.CalculatePath(target, path))
        {
            if(path.status == NavMeshPathStatus.PathComplete)
            {
                return true;
            }
        }
        return false;
    }

    public void StartChase()
    {
        currBehavior = EnemyBehaviors.Chasing;
        if (!chaseSet)
        {
            if(GameManager.Instance) GameManager.Instance.chasingNumber++;
            if(UIManager.Instance) UIManager.Instance.EnemyChasing();
            if(AudioManager.Instance) AudioManager.Instance.PlayNurseAlert(transform.position);
            chaseSet = true;
        }

        if (agent.isActiveAndEnabled)
        {
            agent.isStopped = false;
            agent.speed = behavior.chaseSpeed;
            agent.angularSpeed = behavior.chaseTurn;
            agent.avoidancePriority = 30 + Random.Range(0, 20);
        }

        StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(ChasePlayer());
    }

    private IEnumerator DefaultDelay()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.125f);
        }
    }

    private IEnumerator ChasePlayer()
    {
        while (true)
        {
            if(agent.enabled && playerObject)
            {
                if(agent.remainingDistance < 0.75f)
                {
                    currTarget = playerObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position);
                    agent.SetDestination(currTarget);
                } else
                {
                    agent.SetDestination(playerObject.transform.position);
                    currTarget = playerObject.transform.position;  
                }
            }
            yield return new WaitForSeconds(0.125f);
        }
    }

    public void StartPursuit(Vector3 source)
    {
        currBehavior = EnemyBehaviors.Pursuing;
        currTarget = source;

        if (agent.isActiveAndEnabled)
        {
            agent.isStopped = false;
            agent.speed = behavior.chaseSpeed;
            agent.angularSpeed = behavior.chaseTurn;
            agent.avoidancePriority = 50 + Random.Range(0, 20);
        }

        StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(Pursue(source));
    }

    private IEnumerator Pursue(Vector3 source)
    {
        while (true)
        {
            if(agent.enabled)
            {
                agent.SetDestination(source);
                // Debug.Log(Vector3.Distance(source, transform.position));
            }
            yield return new WaitForSeconds(0.125f);
        }
    }

    public void StartPatrol()
    {
        currBehavior = EnemyBehaviors.Patrolling;
        if (chaseSet)
        {
            if(GameManager.Instance) GameManager.Instance.chasingNumber--;
            chaseSet = false;
        }


        StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(Patrol());
    }

    private IEnumerator Patrol()
    {
        do
        {
            currTarget = EnemyManager.instance.waypointPositions[Random.Range(0, EnemyManager.instance.waypointPositions.Count)];
        } while(!PathReachable(currTarget));

        if (agent.isActiveAndEnabled)
        {
            agent.isStopped = false;
            agent.speed = behavior.patrolSpeed;
            agent.angularSpeed = behavior.patrolTurn;
            agent.SetDestination(currTarget);
            agent.avoidancePriority = 70 + Random.Range(0, 20);
        }

        while (true)
        {
            if(agent.enabled && Vector3.Distance(currTarget, transform.position) < 1.1f || !agent.hasPath)
            {
                do
                {
                    currTarget = EnemyManager.instance.waypointPositions[Random.Range(0, EnemyManager.instance.waypointPositions.Count)];
                } while(!PathReachable(currTarget));
                agent.SetDestination(currTarget);
            }

            yield return new WaitForSeconds(0.125f);
        }
    }

    public void StartEscort()
    {
        // Debug.Log("Starting escort");
        Rigidbody playerRB = playerObject.GetComponent<Rigidbody>();
        playerRB.linearVelocity = Vector3.zero;
        playerRB.angularVelocity = Vector3.zero;

        GameManager.Instance.PlayerCaught();
        currBehavior = EnemyBehaviors.Escorting;

        if(UIManager.Instance) UIManager.Instance.PlayerCaught();
        if(AudioManager.Instance) AudioManager.Instance.PlayNurseCaught();

        StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(EscortPlayer());
    }

    private IEnumerator EscortPlayer()
    {
        // Debug.Log("Escorting");
        agent.isStopped = false;
        agent.speed = behavior.escortSpeed + 0.5f;
        agent.angularSpeed = behavior.escortTurn + 50;

        yield return null;
        Rigidbody playerRB = playerObject.GetComponent<Rigidbody>();
        playerRB.linearVelocity = Vector3.zero;
        playerRB.angularVelocity = Vector3.zero;
        agent.isStopped = true;

        Vector3 respawnPoint = GameManager.Instance.playerRespawnPos[0];
        float distance = Mathf.Infinity;
        Vector3 firstCorner = transform.position;

        foreach(Vector3 point in GameManager.Instance.playerRespawnPos)
        {
            NavMeshPath path = new NavMeshPath();
            agent.CalculatePath(point, path);
            yield return null;

            if(path.status == NavMeshPathStatus.PathComplete)
            {
                Vector3[] pathCorners = path.corners;
                Vector3 currPosition = playerObject.transform.position;
                float currDist = 0;
                foreach(Vector3 corner in pathCorners)
                {
                    currDist += Vector3.Distance(currPosition, corner);
                    currPosition = corner;
                }
                // Debug.Log("Point: " + point + ", Dist: " + currDist);
                if(currDist < distance)
                {
                    respawnPoint = point;
                    distance = currDist;
                    firstCorner = pathCorners[0];
                }
            }
        }

        // yield return new WaitForSeconds(0.5f);
        // Debug.Log("walking back");

        agent.avoidancePriority = 9;   
        yield return new WaitForSeconds(0.25f);
        PlayerController playerScript = playerObject.GetComponent<PlayerController>();
        playerScript.ReturnToSafe(respawnPoint);

        agent.isStopped = false;
        agent.speed = behavior.escortSpeed;
        agent.angularSpeed = behavior.escortTurn;

        // Debug.Log(playerAgent.remainingDistance);
        while(!playerScript.returned)
        {
            if(Vector3.Angle(playerObject.transform.forward, transform.forward) > 90f)
            {
                agent.SetDestination(playerObject.transform.position + ((Vector3.Angle(playerObject.transform.right, transform.position - playerObject.transform.position) < 90f ? 1 : -1) * 0.7f * playerObject.transform.right));
            } else
            {
                agent.SetDestination(playerObject.transform.position - (0.7f * playerObject.transform.forward));
            }
            yield return new WaitForSeconds(0.1f);
        }
        yield return null;

        agent.isStopped = true;
        yield return new WaitUntil(() => GameManager.Instance.state == GameManager.GameState.Game);
        StartPatrol();

    }

    void OnCollisionEnter(Collision collision)
    {
        // Debug.Log(collision.impulse.magnitude);
        if(collision.gameObject.tag == "Player" && currBehavior == EnemyBehaviors.Chasing && catchingTimer == 0)
        {
            StopCoroutine(catchCoroutine);
            catchCoroutine = StartCoroutine(ConfirmCatch());
        }
        
        if(currBehavior != EnemyBehaviors.Escorting && catchingTimer < behavior.catchTime / 10 && collision.impulse.magnitude > 15)
        {
            GetHit(0.32f * collision.impulse.magnitude * collision.contacts[0].normal / Time.deltaTime);
        }

    }

    private IEnumerator ConfirmCatch()
    {
        // Debug.Log("Confirming the catch");
        catchingTimer = 0;
        while (catchingTimer < behavior.catchTime && Vector3.Distance(transform.position, playerObject.transform.position) < behavior.catchRadius)
        {
            yield return null;
            catchingTimer += Time.deltaTime;
        }
        // Debug.Log("Exited catch");

        if(catchingTimer >= behavior.catchTime)
        {
            // Debug.Log("You got caught");
            if(GameManager.Instance.state != GameManager.GameState.Caught)
            {
                StartEscort();
            }
        } else
        {
            // Debug.Log("Catch failed");
        }
        catchingTimer = 0;

        while (true)
        {
            yield return null;
        }
    }

    public void GetHit(Vector3 force)
    {
        if(force.magnitude > 0.05f && preHitBehavior != EnemyBehaviors.Escorting)
        {
            preHitBehavior = currBehavior;
            if (chaseSet)
            {
                if(GameManager.Instance) GameManager.Instance.chasingNumber--;
                chaseSet = false;
            }
            currBehavior = EnemyBehaviors.Hit;
            if(AudioManager.Instance) AudioManager.Instance.PlayNurseBoing(transform.position, Mathf.Min(1f, force.magnitude / 300f));
            StopCoroutine(catchCoroutine);
            StopCoroutine(moveCoroutine);
            moveCoroutine = StartCoroutine(TakeKnockback(force));
        }
    }

    private IEnumerator TakeKnockback(Vector3 force)
    {
        yield return null;

        agent.enabled = false;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.AddForce(force);

        yield return new WaitForFixedUpdate();
        yield return new WaitUntil(() => rb.linearVelocity.magnitude < 0.3f);
        // Debug.Log("Knockback ended");

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;

        agent.enabled = true;
        agent.Warp(transform.position);
        
        yield return null;

        if(preHitBehavior == EnemyBehaviors.Chasing)
        {
            StartChase();
        } else if(preHitBehavior == EnemyBehaviors.Pursuing)
        {
            StartPursuit(currTarget);
        } else if(preHitBehavior == EnemyBehaviors.Escorting)
        {
            StartEscort();
        } else
        {
            StartPatrol();
        }

    }

}
