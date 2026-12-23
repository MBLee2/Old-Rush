using System;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine.Audio;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance {get; private set;}
    public enum GameState
    {
        Start,
        Preround,
        Game,
        Postround,
        Caught,
        End
    }
    public GameState state;
    [SerializeField] private string gameName;
    public int bpm; //Current BPM of player
    private List<int> pastBPM = new List<int>();
    private float startTime;
    private int baseBPM = 60; //Resting BPM of player (for calculations)
    private int maxBPM = 100; //Threshold bpm for losing
    public float playerSpeed; //Current player velocity for bpm calculations
    public int chasingNumber; //Number of aides pursuing player

    private GameObject player = null;
    public List<Vector3 >playerRespawnPos;
    public List<Vector3> playerRespawnRot;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
        bpm = baseBPM; //Regular resting heart rate
        startTime = Time.time;
        chasingNumber = 0; //No aides chasing at the start so variable set to 0
    }

    void Start()
    {
        if(SceneManager.GetActiveScene().name == "Start")
        {
            ResetGame();
        }
    }

    void Update()
    {
        if (Keyboard.current.pKey.wasPressedThisFrame || bpm > maxBPM)
        {
            //Debug.Log("Died to heart attack: " + bpm);
            AudioManager.Instance.PlayHeartAttack();
            LoseGame();
            bpm = baseBPM;
        }
    }

    void FixedUpdate()
    {
        if(state == GameState.Game)
        {
            pastBPM.Add(baseBPM + chasingNumber * 10 + (int)playerSpeed * 2);
            if(Time.time - startTime > 8.0f)
            {
                pastBPM.RemoveAt(0);
            }
            if(pastBPM.Count > 0)
            {
                bpm = pastBPM.Sum() / pastBPM.Count;
            } else
            {
                bpm = 60;
            }
            if (UIManager.Instance)
            {
                UIManager.Instance.UpdateBPMText();
            }
        }
    }
    public void ResetGame()
    {
        state = GameState.Start;
        AudioManager.Instance.PlayMenuBGM();
        bpm = baseBPM;
        playerSpeed = 0;
        chasingNumber = 0;
    }
    public void PlayGame()
    {
        ResetGame();
        SceneManager.LoadScene(gameName);
    }

    public void SceneReady()
    {
        state = GameState.Preround;
        //Things to set up before gameplay actually starts
        player = GameObject.FindGameObjectWithTag("Player");
        if (player)
        {
            ClearRespawns();
            AddPlayerRespawn(player.transform.position, player.transform.rotation.eulerAngles);
        }

        StartCoroutine(SetUp());

        state = GameState.Game;
        AudioManager.Instance.PlayGameBGM();
    }

    private IEnumerator SetUp()
    {
        yield return new WaitForSeconds(0.1f);
        EnemyManager.instance.ResetEnemies();
        yield return new WaitForSeconds(0.1f);
        AudioManager.Instance.SetupAudio();
        yield return new WaitForSeconds(0.1f);
        KeyManager.Instance.SetupKeys();
    }

    public void PlayerCaught()
    {
        state = GameState.Caught;

        Rigidbody playerRB = player.GetComponent<Rigidbody>();
        playerRB.linearVelocity = Vector3.zero;
        playerRB.angularVelocity = Vector3.zero;
    }

    public IEnumerator ResetPlayerPos()
    {
        yield return null;
        float startTime = Time.time;
        Rigidbody rb = player.GetComponent<Rigidbody>();
        float playerSize = 2f * player.GetComponent<Collider>().bounds.extents.x;

        Quaternion playerRot = player.transform.rotation;

        Vector3 respawnPos = FindClosestRespawn();
        Vector3 respawnRot = playerRespawnRot[playerRespawnPos.IndexOf(respawnPos)];

        Vector3 playerPos = player.transform.position;
        respawnPos -= 0.6f * new Vector3(-Mathf.Sin(respawnRot.y * Mathf.Deg2Rad), 0, Mathf.Cos(respawnRot.y * Mathf.Deg2Rad));
        while(Vector3.Distance(player.transform.position, respawnPos) > 0.1f)
        {
            Collider[] colliders = Physics.OverlapSphere(player.transform.position, playerSize, LayerMask.GetMask("Default"));
            foreach(Collider col in colliders)
            {
                Rigidbody hitRB = col.gameObject.GetComponent<Rigidbody>();
                if (hitRB)
                {
                    // Debug.Log("hit" + hitRB.gameObject.name);
                    hitRB.AddExplosionForce(1.5f * Mathf.Pow(hitRB.mass, 2), player.transform.position, playerSize);
                }
            }

            float completion = (Time.time - startTime) / 0.25f;
            rb.MovePosition(Vector3.Slerp(playerPos, respawnPos, completion));
            // Debug.Log(Vector3.Distance(player.transform.position, respawnPos));
            yield return null;
        }

        respawnPos += 3.35f * new Vector3(-Mathf.Sin(respawnRot.y * Mathf.Deg2Rad), 0, Mathf.Cos(respawnRot.y * Mathf.Deg2Rad));

        startTime = Time.time;
        while (Quaternion.Angle(player.transform.rotation, Quaternion.Euler(respawnRot)) > 0.5f)
        {
            float completion = (Time.time - startTime) / 0.75f;
            rb.MoveRotation(Quaternion.Slerp(playerRot, Quaternion.Euler(respawnRot), completion));

            yield return null;
        }
        player.transform.rotation = Quaternion.Euler(respawnRot);
        rb.angularVelocity = Vector3.zero;
        yield return new WaitForSeconds(0.25f);
        
        rb.linearVelocity = -4 * player.transform.forward;
        yield return new WaitForSeconds(0.5f);
        state = GameState.Game;
    }

    public void ClearRespawns()
    {
        playerRespawnPos.Clear();
        playerRespawnRot.Clear();
    }

    public void AddPlayerRespawn(Vector3 point, Vector3 rot)
    {
        point.y = player.transform.position.y;
        playerRespawnPos.Add(point);
        playerRespawnRot.Add(rot);
    }

    public Vector3 FindClosestRespawn()
    {
        Vector3 closestRespawn = Vector3.zero;
        float closestDistance = Mathf.Infinity;
        foreach(Vector3 respawn in playerRespawnPos)
        {
            float currDistance = Vector3.Distance(respawn, player.transform.position);
            if(currDistance < closestDistance)
            {
                closestRespawn = respawn;
                closestDistance = currDistance;
            }
        }

        return closestRespawn;
    }

    public void EndGame()
    {
        if (state == GameState.End)
        {
            return;
        }
        StartCoroutine(Death("End"));
    }

    public void LoseGame()
    {
        if (state == GameState.End)
        {
            return;
        }
        StartCoroutine(Death("Lose"));
    }

    IEnumerator Death(string scene)
    {
        state = GameState.Postround;
        if(scene == "Lose")
        {
            UIManager.Instance.TriggerScreenDeath();
            yield return new WaitForSeconds(3f);
        }
        AudioManager.Instance.StopAllSounds();
        state = GameState.End;
        SceneManager.LoadScene(scene);
        if(scene == "Lose")
        {
            AudioManager.Instance.PlayLoseSound();
        } else
        {
            AudioManager.Instance.PlayWinSound();
        }
        AudioManager.Instance.PlayMenuBGM();
    }
}
