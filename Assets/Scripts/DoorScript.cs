using System;
using System.Collections;
using UnityEngine;

public class DoorScript : MonoBehaviour
{
    public GameObject requiredKey;
    public bool unlocked = true;
    public float openAngle = -90;
    public float openTime = 0.75f;
    public float closeTime = 0.75f;
    private Vector3 startRotation;
    private bool opened = false;
    private string requiredKeyName;
    public enum doorType
    {
        Unlocked,
        BathroomLocked,
        StaffLocked,
        Final,
    }
    public doorType myType;
    private Coroutine currAction;
    public bool sliding;
    private bool UIupdated = false;

    void Start()
    {
        startRotation = transform.rotation.eulerAngles;
        if (GetComponentInParent<SafeZoneScript>() != null){
            unlocked = GetComponentInParent<SafeZoneScript>().unlocked;
            requiredKey = GetComponentInParent<SafeZoneScript>().keyType;
        }
        if (requiredKey)
        {
            requiredKeyName = requiredKey.GetComponent<KeyScript>().type;
        }
        currAction = StartCoroutine(DefaultDelay());
    }

    private IEnumerator DefaultDelay()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.125f);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!opened && unlocked && (other.gameObject.tag == "Player" || (other.gameObject.tag == "Enemy" && !GetComponentInParent<SafeZoneScript>())))
        {
            if(AudioManager.Instance) AudioManager.Instance.PlayDoorOpen(transform.position);
            StartOpenDoor(Vector3.Angle(transform.forward, other.transform.position - transform.position) < 90);
        }
    }

    void OnTriggerStay(Collider other)
    {
        if(unlocked && !opened && (other.gameObject.tag == "Player" || (other.gameObject.tag == "Enemy" && !GetComponentInParent<SafeZoneScript>())))
        {
            if(AudioManager.Instance) AudioManager.Instance.PlayDoorOpen(transform.position);
            StartOpenDoor(Vector3.Angle(transform.forward, other.transform.position - transform.position) < 90);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.CompareTag("Wall") && GetComponentInChildren<BoxCollider>()) Debug.Log("wall impreding");//Physics.IgnoreCollision(GetComponentInChildren<BoxCollider>(), collision.collider, true);
        if(!unlocked && requiredKey && KeyManager.Instance && collision.gameObject.CompareTag("Player"))
        {
            if(KeyManager.Instance.GetPlayerKey(requiredKeyName) > 0)
            {
                // KeyManager.Instance.RemovePlayerKey(requiredKeyName);
                UnlockDoor(Vector3.Angle(transform.forward, collision.transform.position - transform.position) < 90);
                SendMessageUpwards("UnlockSafeRoom", SendMessageOptions.DontRequireReceiver);

                Collider[] cols = Physics.OverlapSphere(transform.position, 1.1f * GetComponent<Collider>().bounds.extents.x, LayerMask.GetMask("Default"));
                foreach(Collider col in cols)
                {
                    if (col.GetComponent<DoorScript>())
                    {
                        col.GetComponent<DoorScript>().UnlockDoor(Vector3.Angle(transform.forward, collision.transform.position - transform.position) < 90);
                    }
                }

                if(requiredKeyName == "Master Key")
                {
                    GameManager.Instance.EndGame();
                }
            } else if(UIManager.Instance)
            {
                UIManager.Instance.NeedKey(requiredKeyName, KeyManager.Instance.keyTypeColors[requiredKeyName]);
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if(opened && (other.gameObject.tag == "Player" || (other.gameObject.tag == "Enemy" && !GetComponentInParent<SafeZoneScript>())))
        {
            StartCloseDoor();
            if(AudioManager.Instance) AudioManager.Instance.PlayDoorOpen(transform.position);
        }
    }
    public void UnlockDoor()
    {
        Debug.Log("Im unlocked");
        if (!UIupdated)
        {
            foreach(GameObject door in GameObject.FindGameObjectsWithTag("Door"))
            {
                if(door.GetComponent<DoorScript>().unlocked && door.GetComponent<DoorScript>().myType == myType)
                {
                    UIupdated = true;
                } 
            }
            if(!UIupdated)
            {
                UIManager.Instance.UpdateTaskText();
                UIupdated = true;
            }
        }
        unlocked = true;
    }
    public void UnlockDoor(bool direction)
    {
        Debug.Log("Im unlocked");
        
        if (!UIupdated)
        {
            foreach(GameObject door in GameObject.FindGameObjectsWithTag("Door"))
            {
                if(door.GetComponent<DoorScript>().unlocked && door.GetComponent<DoorScript>().myType == myType)
                {
                    UIupdated = true;
                } 
            }
            if(!UIupdated)
            {
                UIManager.Instance.UpdateTaskText();
                UIupdated = true;
            }
        }
        unlocked = true;
        StartOpenDoor(direction);
    }

    public void StartOpenDoor(bool reversed)
    {
        StopCoroutine(currAction);
        currAction = StartCoroutine(OpenDoor(reversed));
    }

    private IEnumerator OpenDoor(bool reversed)
    {
        opened = true;
        if(!sliding){
            Quaternion start = transform.rotation;
            Quaternion target = Quaternion.Euler(startRotation + new Vector3(0, openAngle * (reversed ? -1 : 1), 0));
            float startTime = Time.time;

            while(Mathf.Abs(Quaternion.Angle(transform.rotation, target)) > 0.05f)
            {
                // Debug.Log("opening");
                float completion = (Time.time - startTime) / openTime;
                transform.rotation = Quaternion.Slerp(start, target, completion);

                yield return null;
            }

            while (true)
            {
                yield return null;
            }
        }
        else
        {
            Vector3 start = transform.position;
            Vector3 target;
            if (gameObject.name.Contains("Left"))
            {
                target = transform.parent.GetChild(0).transform.position;
            }
            else
            {
                target = transform.parent.GetChild(1).transform.position;
            }

            float startTime = Time.time;

            while(Mathf.Abs(Vector3.Distance(transform.position, target)) > 0.05f)
            {
                float completion = (Time.time - startTime) / openTime;
                transform.position = Vector3.Slerp(start, target, completion);

                yield return null;
            }

            while (true)
            {
                yield return null;
            }

        }
    }

    public void StartCloseDoor()
    {
        StopCoroutine(currAction);
        currAction = StartCoroutine(CloseDoor());
    }

    private IEnumerator CloseDoor()
    {
        opened = false;
        if (!sliding)
        {
            Quaternion start = transform.rotation;
            Quaternion target = Quaternion.Euler(startRotation);
            float startTime = Time.time;

            while(Mathf.Abs(Quaternion.Angle(transform.rotation, target)) > 0.05f)
            {
                float completion = (Time.time - startTime) / closeTime;
                transform.rotation = Quaternion.Slerp(start, target, completion);

                yield return null;
            }

            while (true)
            {
            yield return null;
            }
        }
        else
        {
            Vector3 start = transform.position;
            Vector3 target;
            if (gameObject.name.Contains("Left"))
            {
                target = target = transform.parent.GetChild(2).transform.position;
            }
            else
            {
                target = target = transform.parent.GetChild(3).transform.position;
            }

            float startTime = Time.time;

            while(Mathf.Abs(Vector3.Distance(transform.position, target)) > 0.05f)
            {
                float completion = (Time.time - startTime) / openTime;
                transform.position = Vector3.Slerp(start, target, completion);

                yield return null;
            }

            while (true)
            {
                yield return null;
            }
        }

        
    }
}
