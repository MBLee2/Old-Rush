using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Multiplayer.Center.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI taskText;
    public static UIManager Instance;
    public TextMeshProUGUI BPMText;
    private int dangerBPM = 90;
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI alertText;
    public int maxMessages = 3;
    private List<string> messages = new List<string>();
    private List<float> messageTimes = new List<float>();
    private List<string> tasks = new List<string>();
    private int taskIndex;
    public Image speedLines;

    public Material screenWarningMat;
    public RawImage screenFade;
    private float pastSpeed, highSpeedThreshold = 4f, highSpeedMax = 14f;

    void Awake()
    {
        if (!Instance)
        {
            Instance = this;
            PlayerReturned();
            ScreenBPMEffect(0);
            //DontDestroyOnLoad(this);
        } else
        {
            Destroy(this.gameObject);
        }


        tasks.Add("Find the bathroom key!");
        tasks.Add("Unlock the bathroom!");
        tasks.Add("Pick up the staff room key!");
        tasks.Add("Unlock the staff room!");
        tasks.Add("Pick up the master key!");
        tasks.Add("Escape through the lobby door!");
    }
    private void Start()
    {
        taskIndex = -1;
        UpdateTaskText();
        
            // "<color=black>Keys to collect:</color> " +
            // "<color=red>K</color> " +
            // "<color=blue>K</color> " +
            // "<color=yellow>K</color> " +
            // "<color=green>K</color>\n" +

            // "<color=black>Doors to open:</color> " +
            // "<color=red>D</color> " +
            // "<color=blue>D</color> " +
            // "<color=yellow>D</color> " +
            // "<color=green>D</color>\n" +

            // "<color=black>Goal: Collect all keys to open the front door and escape!</color>";
        

    }
    void Update()
    {
        if (GameManager.Instance && GameManager.Instance.state == GameManager.GameState.Game)
        {
            UpdateMessages();
            UpdateBPMText();
            UpdateScreenEffect();
            UpdateSpeedLines(GameManager.Instance.playerSpeed);
        }
    }
    
    // when a door is opened or key is collected, call this function. All parameters have to be in lower case;
    public void UpdateTaskText()
    {
        //string letter;

        // if (type == "key")
        // {
        //     letter = "K";
        // }
        // else if (type == "door")
        // {
        //     letter = "D";
        // }
        // else
        // {
        //     return;
        // }

        taskIndex++;
        string newText;

        if(taskIndex < tasks.Count - 1){
            newText = new string((taskIndex+1) + ": " + tasks[taskIndex] + "\n" + (taskIndex+2) + ": "+ tasks[taskIndex + 1]); //taskText.text.Replace($"<color={color}>{letter}</color> ","");
        }
        else
        {
            newText = (taskIndex+1) + ": " + tasks[tasks.Count - 1];
        }
        newText.Replace("\n","\n");
        taskText.text = newText;
    }
    public void UpdateBPMText()
    {        BPMText = GameObject.Find("PlayerCanvas1").GetComponentInChildren<TextMeshProUGUI>();
        if(BPMText && GameManager.Instance)
        {
            int currBPM = GameManager.Instance.bpm;
            Color textColor = new Color(1, 1 - (0.025f * (currBPM - 60)), 1 - (0.025f * (currBPM - 60)));
            string colorString = string.Format("<color=#{0}>{1}</color>", ColorUtility.ToHtmlStringRGB(textColor), "BPM: " + GameManager.Instance.bpm);

            if(currBPM > dangerBPM)
            {
                Color warningColor = new Color(1, 0, 0, 0.5f * Mathf.Sin((0.7f * (currBPM - dangerBPM) + 3) * Time.time) + 0.5f);
                string warningString = string.Format("<color=#{0}>{1}</color>", ColorUtility.ToHtmlStringRGBA(warningColor), "Warning: Abnormal Heart Rate");
                alertText.text = "<b>" + warningString + "<b>";
            } else if(GameManager.Instance.state != GameManager.GameState.Caught)
            {
                alertText.text = "";
            }

            BPMText.text = "<b>" + colorString + "</b>";
        }
    }

    public void EnemyChasing()
    {
        if (GameManager.Instance && GameManager.Instance.chasingNumber > 1)
        {
            messages.Add("Nurse <color=#FF0000>saw you x" + GameManager.Instance.chasingNumber + "</color>");
        } else
        {
            messages.Add("Nurse <color=#FF0000>saw you</color>");
        }
        messageTimes.Add(Time.time);
    }

    public void EnemyHear()
    {
        messages.Add("Nurse <color=#FFFF00>heard something</color>");
        messageTimes.Add(Time.time);
    }

    public void EnemyHearPlayer()
    {
        messages.Add("Nurse <color=#FFA500>heard you</color>");
        messageTimes.Add(Time.time);
    }

    public void CheckpointReached()
    {
        messages.Add("Respawn Point set");
        messageTimes.Add(Time.time);
    }

    public void KeyFound(string keyName, Vector3 color)
    {
        Color keyColor = new Color(color.x, color.y, color.z);
        keyName = string.Format("<color=#{0}>{1}</color>", ColorUtility.ToHtmlStringRGB(keyColor), keyName);
        messages.Add(keyName + " obtained");
        messageTimes.Add(Time.time);
    }

    public void NeedKey(string keyName, Vector3 color)
    {
        Color keyColor = new Color(color.x, color.y, color.z);
        keyName = string.Format("<color=#{0}>{1}</color>", ColorUtility.ToHtmlStringRGB(keyColor), keyName);
        messages.Add("You need a " + keyName + " to open this door...");
        messageTimes.Add(Time.time);
    }

    public void UpdateMessages()
    {
        if(messageText)
        {
            messageText.text = "";
            if(messages.Count > 0)
            {
                if(Time.time - messageTimes[0] > 5.0f || messages.Count > maxMessages)
                {
                    messages.RemoveAt(0);
                    messageTimes.RemoveAt(0);
                }

                for(int i = 0; i < Mathf.Min(messages.Count, maxMessages); i++)
                {
                    int index = messages.Count - i - 1;

                    int alpha = (int) Mathf.Clamp(255 * (1 - ((Time.time - messageTimes[index]) / 5)), 0, 255);
                    string alphaString = alpha.ToString("X2");

                    string rawText = string.Format("<alpha=#{0}>{1}", alphaString, messages[index]);
                    string editText = "";

                    int colorIndex = rawText.IndexOf("<color=#");
                    while(colorIndex != -1)
                    {
                        editText += rawText.Substring(0, colorIndex);
                        int endColor = rawText.IndexOf("</color>");

                        editText += string.Format("<color=#{0}>{1}</color>", rawText.Substring(colorIndex + 8, 6) + alphaString, rawText.Substring(colorIndex + 15, endColor - (colorIndex + 15)));
                        if(endColor + 8 <= rawText.Length)
                        {
                            rawText = rawText.Substring(endColor + 8);
                        } else
                        {
                            rawText = "";
                        }
                        colorIndex = rawText.IndexOf("<color=#");
                    }
                    editText += string.Format("<alpha=#{0}>{1}", alphaString, rawText);

                    messageText.text += editText + "\n";
                }
            }
        }
    }

    public void PlayerCaught()
    {
        alertText.text = "You have been found\nAn Aide will escort you to your room";
    }

    public void PlayerReturned()
    {
        alertText.text = "";
    }

    void UpdateSpeedLines(float speed)
    {
        if (speedLines)
        {
            if(GameManager.Instance.state == GameManager.GameState.Game && speed > highSpeedThreshold)
            {
                float calcSpeed = Mathf.Lerp(pastSpeed, speed, 0.02f);
                speedLines.GetComponent<RectTransform>().localScale = Remap(calcSpeed, highSpeedThreshold, highSpeedMax, 3, 1) * Vector3.one;
                Color temp = speedLines.color;
                // Debug.Log(speed);
                temp.a = Remap(calcSpeed, highSpeedThreshold, highSpeedMax, 0, 1);
                speedLines.color = temp;
                pastSpeed = calcSpeed;
            } else
            {
                Color temp = speedLines.color;
                temp.a = 0;
                speedLines.color = temp;
            }
        }
    }

    void UpdateScreenEffect()
    {
        if (GameManager.Instance && GameManager.Instance.bpm > 85)
        {
            ScreenBPMEffect((GameManager.Instance.bpm - 85f) / 18f * (1 + 0.2f * Mathf.Sin(Time.deltaTime)));
        } else
        {
            ScreenBPMEffect(0);
        }
    }

    public void TriggerScreenDeath()
    {
        StartCoroutine(ScreenDeath());
    }

    private IEnumerator ScreenDeath()
    {
        yield return null;
        float startRadius = screenWarningMat.GetFloat("_Vignette_radius");
        // Debug.Log(startRadius);
        float endRadius = 0.05f;
        float startTime = Time.time;
        float completion = 0;
        while(completion < 1f)
        {
            completion = (Time.time - startTime) / 0.05f;
            screenWarningMat.SetFloat("_Vignette_radius", Mathf.Lerp(startRadius, endRadius, completion));
            // Debug.Log("Fade in: " + screenWarningMat.GetFloat("_Vignette_radius") + ", " + (screenWarningMat.GetFloat("_Vignette_radius") - endRadius));
            yield return null;
        }
        yield return new WaitForSeconds(0.1f);

        startRadius = endRadius;
        // Debug.Log(startRadius);
        endRadius = 0.9f;
        // Debug.Log(endRadius);
        startTime = Time.time;
        completion = 0;
        while(completion < 1f)
        {
            completion = (Time.time - startTime) / 2.85f;
            screenWarningMat.SetFloat("_Vignette_radius", Mathf.Lerp(startRadius, endRadius, completion));
            // Debug.Log("Fade out: " + screenWarningMat.GetFloat("_Vignette_radius"));
            if (screenFade)
            {
                Color temp = screenFade.color;
                temp.a = Mathf.Lerp(0.15f, 1, completion);
                screenFade.color = temp;
            }

            yield return null;
        }
    }

    void ScreenBPMEffect(float intensity)
    {
        if (screenWarningMat)
        {
            float targetRadius = Remap(intensity, 0, 1, 0.9f, 0.33f);
            screenWarningMat.SetFloat("_Vignette_radius", targetRadius);
        }
    }

    private float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
    {
        return Mathf.Lerp(toMin, toMax, Mathf.InverseLerp(fromMin, fromMax, value));
    }
}
    