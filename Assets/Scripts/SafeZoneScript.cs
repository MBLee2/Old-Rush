using System.Linq;
using UnityEngine;

public class SafeZoneScript : MonoBehaviour
{

    public bool unlocked = false;
    public GameObject keyType;
    private Collider col;
    private MeshRenderer mesh;
    public Material lockedMat, unlockedMat;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        col = GetComponent<Collider>();
        mesh = GetComponent<MeshRenderer>();

        col.isTrigger = true;
    }

    public void UnlockSafeRoom()
    {
        unlocked = true;
        col.isTrigger = true;

        BroadcastMessage("UnlockDoor");
    }

    void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == "Player" && keyType.GetComponent<KeyScript>().type == "Bathroom Key")
        {
            DoorScript[] doorScripts = GetComponentsInChildren<DoorScript>();
            Vector3 firstRespawn = GameManager.Instance.playerRespawnPos[0];
            if(GameManager.Instance && !col.bounds.Contains(firstRespawn + 2 * (col.bounds.center - firstRespawn).normalized))
            {
                GameManager.Instance.ClearRespawns();
                if(doorScripts.Length > 0)
                {
                    foreach(DoorScript script in doorScripts)
                    {
                        GameObject obj = script.transform.parent.gameObject;
                        Vector3 pos = obj.transform.position + (0f * transform.right) + (-1f * transform.forward);
                        pos.y = other.transform.position.y;
                        GameManager.Instance.AddPlayerRespawn(pos, obj.transform.rotation.eulerAngles + new Vector3(0, 180, 0));
                    }
                } else
                {
                    GameManager.Instance.AddPlayerRespawn(transform.position, transform.rotation.eulerAngles);
                }
                // Debug.Log(col.bounds.Contains(GameManager.Instance.playerRespawnPos[0]));
                if(UIManager.Instance) UIManager.Instance.CheckpointReached();
            }
            
        }
    }
}
