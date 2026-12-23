using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Composites;
using UnityEngine.UI;

public class AltPLayerController : MonoBehaviour
{

    private Rigidbody rb; //Player rigidbody component
    private GameObject right; //Anchor at right side of player
    private GameObject left; //Anchor at left side of player
    public static PlayerControls inputActions; //Player Controller object
    [SerializeField] private float speedMultiplier; //Speed multiplier for player 
    [SerializeField] private GameObject explosionEffect;
    private float rightDirection; //direction of the right wheel (0, 1 or -1)
    private float leftDirection; //direction of the left wheel (0, 1 or -1)
    private bool moving;

        void Awake()
    {
        //InÄ±tializing variables
        inputActions = new PlayerControls();
        rb = gameObject.GetComponent<Rigidbody>();
        right = GameObject.Find("Right");
        left = GameObject.Find("Left");
        rb.maxLinearVelocity = 5;
        rb.maxAngularVelocity = 5;
        moving = false;
    }

    void Start()
    {
        if(GameManager.Instance != null)GameManager.Instance.SceneReady();
    }

    void OnEnable(){
        inputActions.Enable();
        //Movement functions are called only when buttons are pressed
        inputActions.Move.LeftWheel.performed += OnMoveLeft;
        inputActions.Move.LeftWheel.canceled += OnMoveLeft;
        inputActions.Move.RightWheel.performed += OnMoveRight;
        inputActions.Move.LeftWheel.canceled += OnMoveRight;
    }

    void OnDisable(){
        //Movement functions are called only when buttons are pressed
        inputActions.Move.LeftWheel.performed -= OnMoveLeft;
        inputActions.Move.LeftWheel.canceled -= OnMoveLeft;
        inputActions.Move.RightWheel.performed -= OnMoveRight;
        inputActions.Move.LeftWheel.canceled -= OnMoveRight;
        inputActions.Disable();

        StopAllCoroutines(); //Stops running timers
    }

    private void OnMoveRight(InputAction.CallbackContext context){
        rightDirection = -context.ReadValue<float>(); //Gets wheel direction
    }

    private void OnMoveLeft(InputAction.CallbackContext context){
        leftDirection = -context.ReadValue<float>(); //Gets wheel direction
    }

    void FixedUpdate(){

            if(Mathf.Abs(rightDirection)> 0.1f && Mathf.Abs(leftDirection)> 0.1f && Mathf.Sign(rightDirection) == Mathf.Sign(leftDirection)) //Checks if both wheels move the same way
            {
                rb.AddForceAtPosition(gameObject.transform.forward * rightDirection * speedMultiplier * 5, gameObject.transform.position);
                //rb.linearVelocity += transform.forward * speedMultiplier * rightDirection;
            }
            else //If both sides do not have the same direction
            {
                if(Mathf.Abs(rightDirection)> 0.1f)
                {
                    if(AudioManager.Instance)AudioManager.Instance.PlaySqueak();
                    rb.AddForceAtPosition(right.transform.forward * rightDirection * speedMultiplier * 3, right.transform.position);
                    //rb.angularVelocity -= transform.up * speedMultiplier * rightDirection;   
                }
                if(Mathf.Abs(leftDirection)> 0.1f)
                {
                    if(AudioManager.Instance)AudioManager.Instance.PlaySqueak();
                    rb.AddForceAtPosition(left.transform.forward * leftDirection * speedMultiplier * 3, left.transform.position);
                    //rb.angularVelocity += transform.up * speedMultiplier * leftDirection;
                } 
            }                



        if(GameManager.Instance != null) GameManager.Instance.playerSpeed = (int)rb.linearVelocity.magnitude; //Setting player speed in game manager for bpm calculations

        float horizontalVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;
        if (!moving && horizontalVelocity > 0.05f)
        {
            StartPlayerMovement();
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
        while(horizontalVelocity > 0.05f)
        {
            AudioManager.Instance.UpdateMovement(horizontalVelocity);
            yield return new WaitForSeconds(0.125f);
            horizontalVelocity = (new Vector2(rb.linearVelocity.x, rb.linearVelocity.z)).magnitude;
        }
        moving = false;
        AudioManager.Instance.EndPlayerMovement();
    }

    void OnCollisionEnter(Collision collision)
    {
        if(!collision.gameObject.CompareTag("Enemy") && !collision.gameObject.CompareTag("Ground"))
        {
            //Instantiate(explosionEffect, transform.position, Quaternion.identity);
            //StartCoroutine(DeleteExplosion());
        }
    }

}