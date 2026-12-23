using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class KeyManager : MonoBehaviour
{
    public static KeyManager Instance;

    public int[] startingKeys;
    public GameObject[] keyTypes;
    public Vector3[] keyColors;
    public Dictionary<string, Vector3> keyTypeColors = new Dictionary<string, Vector3>();

    public Dictionary<string, int> playersKeys = new Dictionary<string, int>();

    void Awake()
    {
        if (!Instance)
        {
            Instance = this;
            for(int i = 0; i < keyTypes.Length; i++)
            {
                string typeName = keyTypes[i].GetComponent<KeyScript>().type;
                playersKeys.Add(typeName, 0);
                keyTypeColors.Add(typeName, i < keyColors.Length ? keyColors[i] : new Vector3(i, 255, 255));
            }
        } else
        {
            Destroy(this.gameObject);
        }
    }

    public void SetupKeys()
    {
        for(int i = 0; i < keyTypes.Length; i++)
        {
            if(i < startingKeys.Length)
            {
                StartCoroutine(SpawnKey(keyTypes[i], startingKeys[i]));
            } else
            {
                StartCoroutine(SpawnKey(keyTypes[i], 1));
            }
        }
    }

    public IEnumerator SpawnKey(GameObject type, int num)
    {
        for(int i = 0; i < num; i++)
        {
            GameObject key = Instantiate(type);
            key.name = type.name;
            yield return new WaitForSeconds(0.05f);
        }
    }

    public void GivePlayerKey(string type)
    {
        playersKeys[type]++;
    }

    public void RemovePlayerKey(string type)
    {
        playersKeys[type]--;
    }

    public int GetPlayerKey(string type)
    {
        return playersKeys[type];
    }

    public void DespawnKey(GameObject key)
    {
        Destroy(key);
    }
}
