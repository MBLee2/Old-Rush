using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Composites;
using UnityEngine.UI;

public class EasonPlayerController : MonoBehaviour
{

    private Rigidbody rb; //Player rigidbody component
    private GameObject right; //Anchor at right side of player
    private GameObject left; //Anchor at left side of player
    public static PlayerControls inputActions; //Player Controller object
    [SerializeField] private float speedMultiplier; //Speed multiplier for player 
    [SerializeField] private GameObject explosionEffect;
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
    private bool stopping;

        void Awake()
    {
        //InÃ„Â±tializing variables
        inputActions = new PlayerControls();
        rb = gameObject.GetComponent<Rigidbody>();
        right = GameObject.Find("Right");
        left = GameObject.Find("Left");
        delayed = false;
        rb.maxLinearVelocity = 5;
        rb.maxAngularVelocity = 5;
        moving = false;
    }

    void Start()
    {
        if(GameManager.Instance != null)
            GameManager.Instance.SceneReady();
    }

    void OnEnable(){
        inputActions.Enable();
        //Movement functions are called only when buttons are pressed
        inputActions.Move.LeftWheel.performed += OnMoveLeft;
        inputActions.Move.RightWheel.performed += OnMoveRight;
    }

    void OnDisable(){
        //Movement functions are called only when buttons are pressed
        inputActions.Move.LeftWheel.performed -= OnMoveLeft;
        inputActions.Move.RightWheel.performed -= OnMoveRight;
        inputActions.Disable();

        StopAllCoroutines(); //Stops running timers
        leftTimer = null;
        rightTimer = null;
        rightTurnTimer = null;
        leftTurnTimer = null;
        movementTimer = null;
    }

    private void OnMoveRight(InputAction.CallbackContext context){
        float input = context.ReadValue<float>(); //Gets wheel direction

        if(Mathf.Abs(input) < 0.15f)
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
            //Starts delay for movement syncing with left side
            delayed = true;

            if(movementTimer != null)
                StopCoroutine(movementTimer); //Stops old delay

            movementTimer = StartCoroutine(MovementWait());
        }
    }

    private void OnMoveLeft(InputAction.CallbackContext context){
        float input = context.ReadValue<float>(); //Gets wheel direction

        if(Mathf.Abs(input) < 0.15f)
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
            //Starts delay for movement syncing with right side
            delayed = true;

            if(movementTimer != null)
                StopCoroutine(movementTimer); //Stops old delay

            movementTimer = StartCoroutine(MovementWait());
        }
    }


    void Update()
    {
        //Debug.Log(stopping);
    }


    void FixedUpdate(){
        if (!delayed) //Moves only if movement is not being delayed for sync
        {
            if(Mathf.Abs(rightDirection)> 0.1f && Mathf.Abs(leftDirection)> 0.1f && Mathf.Sign(rightDirection) == Mathf.Sign(leftDirection)) //Checks if both wheels move the same way
            {
                rb.angularVelocity = Vector3.zero; //Turning disabled to allow more precise movement
                rb.linearVelocity += transform.forward * speedMultiplier * rightDirection * 0.5f;
                //Directions reset for next cycle
                rightDirection = 0;
                leftDirection = 0;
            }
            else //If both sides do not have the same direction
            {
                
                if(Mathf.Abs(rightDirection)> 0.1f)
                {
                    if(AudioManager.Instance)
                        AudioManager.Instance.PlaySqueak();

                    float rightTurnPower = Mathf.Max(0f, 0.35f-rightTimeDelta); //Prevents reversed turns
                    rb.angularVelocity -= Vector3.up * speedMultiplier * rightDirection * rightTurnPower * 0.35f;
                }

                if(Mathf.Abs(leftDirection)> 0.1f)
                {
                    if(AudioManager.Instance)
                        AudioManager.Instance.PlaySqueak();

                    float leftTurnPower = Mathf.Max(0f, 0.35f-leftTimeDelta); //Prevents reversed turns
                    rb.angularVelocity += Vector3.up * speedMultiplier * leftDirection * leftTurnPower * 0.35f;
                } 
                
                rightDirection = 0; // Direction reset
                leftDirection = 0; // Direction reset
            }                

        }

        float gravity = rb.linearVelocity.y;
        rb.linearVelocity = Vector3.Project(rb.linearVelocity, gameObject.transform.forward);
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, gravity, rb.linearVelocity.z);

        if(GameManager.Instance != null)
            GameManager.Instance.playerSpeed = (int)rb.linearVelocity.magnitude; //Setting player speed in game manager for bpm calculations

        float horizontalVelocity = (new Vector2(rb.linearVelocity.x, rb.linearVelocity.z)).magnitude;

        if (!moving && horizontalVelocity > 0.05f)
            StartPlayerMovement();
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

        while(horizontalVelocity > 0.05f)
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
        yield return new WaitForSeconds(0.15f);

        if(leftInputs.Count < 2)
        {
            leftInputs.Clear(); //Clears list if enough inputs arent in the list by reset time
            timingLeft = false; //Stops turn timer
        }

        leftTimer = null; //Timer finished
    }

    IEnumerator StartTimerRight() //Coroutine that ensures movement list only has the latest inputs
    {
        yield return new WaitForSeconds(0.15f);

        if(rightInputs.Count < 2)
        {
            rightInputs.Clear(); //Clears list if enough inputs arent in the list by reset time
            timingRight = false; //Stops turn timer
        }

        rightTimer = null; //Timer finished
    }

    IEnumerator MovementWait() //General delay courotine to sync movements for both right and left wheel
    {
        yield return new WaitForSeconds(0.1f); 
        delayed = false;
        movementTimer = null; //Timer finished
    }

    void OnCollisionEnter(Collision collision)
    {
        if(!collision.gameObject.CompareTag("Enemy") && !collision.gameObject.CompareTag("Ground"))
        {
            //Instantiate(explosionEffect, transform.position, Quaternion.identity);
            //StartCoroutine(DeleteExplosion());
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

}