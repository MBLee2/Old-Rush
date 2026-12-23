using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Composites;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("Camera Shake")]
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private float shakeIntensity;
    [SerializeField] private float shakeTime;
    private Rigidbody rb; //Player rigidbody component
    private GameObject right; //Anchor at right side of player
    private GameObject left; //Anchor at left side of player
    [Header("Movement")]
    public static PlayerControls inputActions; //Player Controller object
    [SerializeField] private float speedMultiplier; //Speed multiplier for player 
    [Header("Animation")]
    public Animator leftAnim;
    public GameObject explosionEffect;
    private float rightDirection; //direction of the right wheel (0, 1 or -1)
    private float leftDirection; //direction of the left wheel (0, 1 or -1)
    private List<float> leftInputs = new List<float>(); //List for the inputs for the left wheel
    private List<float> rightInputs = new List<float>(); //List for the inputs for the left wheel
    private bool delayed; //Boolean for movement delay (used to sync movement)
    private bool timingRight;
    private bool timingLeft;

    //Keeps track of running coroutines
    private Coroutine leftTimer;
    private Coroutine rightTimer;
    private Coroutine movementTimer;
    private Coroutine rightTurnTimer;
    private Coroutine leftTurnTimer;

    private float rightTimeDelta;
    private float leftTimeDelta;
    private bool moving;
    public bool safe;
    private float moveThreshold = 0.05f;
    private bool beingPushed = false;
    private NavMeshAgent agent;
    public bool returned;

    void Awake()
    {
        //InÃ„Â±tializing variables
        inputActions = new PlayerControls();
        rb = gameObject.GetComponent<Rigidbody>();

        agent = GetComponent<NavMeshAgent>();
        agent.enabled = false;
        agent.avoidancePriority = 0;
        returned = true;

        right = GameObject.Find("PlayerRight");
        left = GameObject.Find("PlayerLeft");
        delayed = false;
        rb.maxLinearVelocity = 15;
        rb.maxAngularVelocity = 2;
        moving = false;
    }

    
    void Start()
    {
        rb.maxLinearVelocity = 15;
        rb.maxAngularVelocity = 2;

        safe = false;
        if(GameManager.Instance != null)
            GameManager.Instance.SceneReady();
    }

    void OnEnable(){
        inputActions.Enable();
        //Movement functions are called only when buttons are pressed
        inputActions.Move.LeftWheel.started += OnMoveLeft;
        inputActions.Move.RightWheel.started += OnMoveRight;
    }

    void OnDisable(){
        //Movement functions are called only when buttons are pressed
        inputActions.Move.LeftWheel.started -= OnMoveLeft;
        inputActions.Move.RightWheel.started -= OnMoveRight;
        inputActions.Disable();

        StopAllCoroutines(); //Stops running timers
        leftTimer = null;
        rightTimer = null;
        rightTurnTimer = null;
        leftTurnTimer = null;
        movementTimer = null;
    }

    private void OnMoveRight(InputAction.CallbackContext context){
        if(GameManager.Instance && GameManager.Instance.state == GameManager.GameState.Game){
        float input = context.ReadValue<float>(); //Gets wheel direction

        if(Mathf.Abs(input) < moveThreshold)
            return; //Ignores empty input

        rightInputs.Add(input); //Adds input to the list of inputs to check if wheel has been pushed

        if(rightTimer != null)
            StopCoroutine(rightTimer); //Stops old timer

        rightTimer = StartCoroutine(StartTimerRight()); //Starts timer to delete inputs for right side if the player takes too long

        if(rightInputs.Count == 1)
        {
            timingRight = true; //Starts timing on first input

            if(rightTurnTimer != null)
                StopCoroutine(rightTurnTimer); //Stops old timer

            rightTurnTimer = StartCoroutine(TurnTimeRight());
        }

        if(rightInputs.Count > 1) 
        {
            rightDirection = rightInputs[0]; //Sets direction according to first button pressed in scrolling motion
            timingRight = false;
            rightInputs.Clear(); //Clears list for next cycle

            if(movementTimer != null)
                StopCoroutine(movementTimer); //Stops old delay

            if (!delayed)
            {
                //Starts delay for movement syncing with left side
                delayed = true;
                movementTimer = StartCoroutine(MovementWait());
            } else
            {
                delayed = false;
            }

        }
        }
    }

    private void OnMoveLeft(InputAction.CallbackContext context){
        if(GameManager.Instance && GameManager.Instance.state == GameManager.GameState.Game){
        float input = context.ReadValue<float>(); //Gets wheel direction

        if(Mathf.Abs(input) < moveThreshold)
            return; //Ignores empty input

        leftInputs.Add(input); //Adds input to the list of inputs to check if wheel has been pushed

        if(leftTimer != null)
            StopCoroutine(leftTimer); //Stops old timer

        leftTimer = StartCoroutine(StartTimerLeft()); //Starts timer to delete inputs for left side if the player takes too long

        if(leftInputs.Count == 1)
        {
            timingLeft = true; //Starts timing on first input

            if(leftTurnTimer != null)
                StopCoroutine(leftTurnTimer); //Stops old timer

            leftTurnTimer = StartCoroutine(TurnTimeLeft());
        }

        if(leftInputs.Count > 1)
        {
            leftDirection = leftInputs[0]; //Sets direction according to first button pressed in scrolling motion
            timingLeft = false;
            leftInputs.Clear();  //Clears list for next cycle
            
            if(movementTimer != null)
                StopCoroutine(movementTimer); //Stops old delay

            if (!delayed)
            {
                //Starts delay for movement syncing with left side
                delayed = true;
                movementTimer = StartCoroutine(MovementWait());
            } else
            {
                delayed = false;
            }

        }
        }
    }


    void Update()
    {
        //0Debug.Log(rb.linearVelocity.magnitude);
    }


    void FixedUpdate(){
        if(GameManager.Instance && GameManager.Instance.state == GameManager.GameState.Game)
        { 
            if (!delayed) //Moves only if movement is not being delayed for sync
            {
                if(Mathf.Abs(rightDirection)> moveThreshold && Mathf.Abs(leftDirection)> moveThreshold && Mathf.Sign(rightDirection) == Mathf.Sign(leftDirection)) //Checks if both wheels move the same way
                {
                    rb.angularVelocity = Vector3.zero; //Turning disabled to allow more precise movement
                    // rb.linearVelocity += transform.forward * speedMultiplier * rightDirection * 0.5f;
                    //float buildMultiplier = 1f;
                    // fix the build movement issue
                    // #if !UNITY_EDITOR
                    // buildMultiplier = 3f;
                    // #endif

                    rb.AddForce(speedMultiplier * rightDirection * right.transform.forward * 35f);
                    //rb.AddForceAtPosition(speedMultiplier * rightDirection  * right.transform.forward * 35f, gameObject.transform.position);
                    if(rb.linearVelocity.magnitude > rb.maxLinearVelocity * 0.8 && AudioManager.Instance) AudioManager.Instance.PlayZoom();
                    //Directions reset for next cycle
                    rightDirection = 0;
                    leftDirection = 0;
                    // leftAnim.SetBool("Forwards?", rightDirection > 0);
                    // leftAnim.SetTrigger("Pushing");
                }
                else //If both sides do not have the same direction
                {
                    
                    if(Mathf.Abs(rightDirection)> moveThreshold)
                    {
                        if(AudioManager.Instance) AudioManager.Instance.PlaySqueak();
                        //if(Mathf.Sign(rb.angularVelocity.y) == -Mathf.Sign(leftDirection)) rb.angularVelocity = Vector3.zero;
                        float rightTurnPower = Mathf.Max(0f, 0.7f-1.5f*rightTimeDelta); //Prevents reversed turns
                        rb.AddForceAtPosition(speedMultiplier * rightDirection * rightTurnPower * right.transform.forward * 5.5f, right.transform.position);
                        //rb.angularVelocity -= Vector3.up * speedMultiplier * rightDirection * rightTurnPower * 0.35f;
                    }

                    if(Mathf.Abs(leftDirection)> moveThreshold)
                    {
                        if(AudioManager.Instance) AudioManager.Instance.PlaySqueak();
                        //if(Mathf.Sign(rb.angularVelocity.y) == Mathf.Sign(leftDirection)) rb.angularVelocity = Vector3.zero;
                        float leftTurnPower = Mathf.Max(0f, 0.7f-1.5f*leftTimeDelta); //Prevents reversed turns
                        rb.AddForceAtPosition(speedMultiplier * leftDirection * leftTurnPower * left.transform.forward * 5.5f, left.transform.position);
                        // leftAnim.SetBool("Forwards?", leftDirection > 0);
                        // leftAnim.SetTrigger("Pushing");
                        //rb.angularVelocity += Vector3.up * speedMultiplier * leftDirection * leftTurnPower * 0.35f;
                    } 
                    
                    rightDirection = 0; // Direction reset
                    leftDirection = 0; // Direction reset

                    //Debug.Log(rb.angularVelocity.magnitude);
                }                

            }

            float gravity = rb.linearVelocity.y;
            rb.linearVelocity = Vector3.Project(rb.linearVelocity, gameObject.transform.forward);
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, gravity, rb.linearVelocity.z);


            float horizontalVelocity = (new Vector2(rb.linearVelocity.x, rb.linearVelocity.z)).magnitude;
            if(GameManager.Instance != null)
                GameManager.Instance.playerSpeed = horizontalVelocity; //Setting player speed in game manager for bpm calculations

            if (!moving && horizontalVelocity > moveThreshold)
                StartPlayerMovement();

            if(rb.linearVelocity.magnitude < moveThreshold)
                rb.linearVelocity = Vector3.zero;

            if(rb.angularVelocity.magnitude < moveThreshold)
                rb.angularVelocity = Vector3.zero;
        }
    }

    private void StartPlayerMovement()
    {
        moving = true;

        if (AudioManager.Instance)
        {
            AudioManager.Instance.StartPlayerMovement();
            StartCoroutine(PlayerMovement());
        }
        
    }

    private IEnumerator PlayerMovement()
    {
        float horizontalVelocity = (new Vector2(rb.linearVelocity.x, rb.linearVelocity.z)).magnitude;

        while(horizontalVelocity > moveThreshold)
        {
            AudioManager.Instance.UpdateMovement(horizontalVelocity);
            yield return new WaitForSeconds(0.125f);
            horizontalVelocity = (new Vector2(rb.linearVelocity.x, rb.linearVelocity.z)).magnitude;
        }

        moving = false;
        AudioManager.Instance.EndPlayerMovement();
    }

    IEnumerator StartTimerLeft() //Coroutine that ensures movement list only has the latest inputs
    {
        yield return new WaitForSeconds(0.25f);

        if(leftInputs.Count != 2)
        {
            leftInputs.Clear(); //Clears list if enough inputs arent in the list by reset time
            timingLeft = false; //Stops turn timer
        }

        leftTimer = null; //Timer finished
    }

    IEnumerator StartTimerRight() //Coroutine that ensures movement list only has the latest inputs
    {
        yield return new WaitForSeconds(0.25f);

        if(rightInputs.Count != 2)
        {
            rightInputs.Clear(); //Clears list if enough inputs arent in the list by reset time
            timingRight = false; //Stops turn timer
        }

        rightTimer = null; //Timer finished
    }

    IEnumerator MovementWait() //General delay courotine to sync movements for both right and left wheel
    {
        yield return new WaitForSeconds(0.2f); 
        delayed = false;
        movementTimer = null; //Timer finished
    }

    void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.tag == "Enemy")
        {
            beingPushed = true;
            // Debug.Log("I'm being pushed");
        }

        if(collision.gameObject.tag == "Wall")
        {
            //Debug.Log(GameManager.Instance.playerSpeed);
            if(GameManager.Instance.playerSpeed > 10)
            {
                cameraShake.ShakeCamera(shakeIntensity, shakeTime);
            }
            // Debug.Log(collision.impulse.magnitude);
            if(!beingPushed && collision.impulse.magnitude > 40f && GameManager.Instance)
            {
                Debug.Log("Died to collision: " + collision.impulse.magnitude);
                AudioManager.Instance.PlayCrash();
                GameManager.Instance.LoseGame();
            }
        }else if(collision.gameObject.tag == "Respawn")
        {
            AudioManager.Instance.PlaySafeRoomBGM();
        }
    }


    
    void OnCollisionExit(Collision collision)
    {
        if(collision.gameObject.tag == "Wall")
        {
            beingPushed = false;
            // Debug.Log("I'm not being pushed");
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == "Respawn")
        {
            AudioManager.Instance.PlaySafeRoomBGM();
        }else if(other.gameObject.tag == "Finish" && GameManager.Instance)
        {
            AudioManager.Instance.PlayWinSound();
            GameManager.Instance.EndGame();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if(other.gameObject.tag == "Respawn")
        {
            AudioManager.Instance.PlayGameBGM();
        }
    }

    IEnumerator TurnTimeRight()
    {
        rightTimeDelta = 0;

        while(timingRight)
        {
            rightTimeDelta += Time.deltaTime;
            yield return null;
        }

        rightTurnTimer = null;
        yield return null;

    }

    IEnumerator TurnTimeLeft()
    {
        leftTimeDelta = 0;

        while(timingLeft)
        {
            leftTimeDelta += Time.deltaTime;
            yield return null;
        }

        leftTurnTimer = null;
        yield return null;

    }

    private void CheckStopping()
    {
       //float a = context.ReadValue<float>();
        //Debug.Log(a);
    }

    public void ReturnToSafe(Vector3 respawnPoint)
    {
        returned = false;
        rb.isKinematic = true;
        agent.enabled = true;
        StartCoroutine(ReturnTimer(respawnPoint));
    }

    private IEnumerator ReturnTimer(Vector3 respawnPoint)
    {
        agent.SetDestination(respawnPoint);
        Debug.Log(Vector3.Distance(transform.position, respawnPoint));
        while(Vector3.Distance(transform.position, respawnPoint) > 2.75f) { 
            Debug.Log(Vector3.Distance(transform.position, respawnPoint));
            yield return new WaitForSeconds(0.1f); 
        }
        Debug.Log("returned");
        yield return null;

        if(UIManager.Instance) UIManager.Instance.PlayerReturned();
        agent.enabled = false;
        returned = true;
        rb.isKinematic = false;
        StartCoroutine(GameManager.Instance.ResetPlayerPos());
    }


}