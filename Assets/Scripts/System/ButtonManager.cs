using System.Collections;
using UnityEngine;

public class ButtonManager : MonoBehaviour
{
    private float buttonClickDelay = 0.25f;

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Joystick1Button0))
        {
            StartGame();
        }else if (Input.GetKeyDown(KeyCode.Joystick1Button1))
        {
            ExitGame();
        }else if (Input.GetKeyDown(KeyCode.Joystick1Button2))
        {
           OpenTutorial(); 
        }else if (Input.GetKeyDown(KeyCode.Joystick1Button3))
        {
           OpenTutorial(); 
        }
    }

    public void StartGame()
    {
        StartCoroutine(SoundAndStart());
    }

    public void ExitGame()
    {
        StartCoroutine(SoundAndExit());
    }

    IEnumerator SoundAndStart()
    {
        AudioManager.Instance.PlayButtonClick();
        yield return new WaitForSeconds(buttonClickDelay);
        Debug.Log("start game");
        GameManager.Instance.PlayGame();
    }

    IEnumerator SoundAndExit()
    {
        AudioManager.Instance.PlayButtonClick();
        yield return new WaitForSeconds(buttonClickDelay);
        Debug.Log("exit game");
        Application.Quit();
    }

    public void Toggle()
    {
        AudioManager.Instance.PlayButtonOver();
    }

    public void OpenTutorial()
    {
        GameObject tutorialScreen = GameObject.Find("TutorialScreen");
        for(int i = 0; i < tutorialScreen.transform.childCount; i++)
        {
            tutorialScreen.transform.GetChild(i).GetComponent<UnityEngine.UI.Image>().enabled = true;
            if(tutorialScreen.transform.GetChild(i).GetComponent<UnityEngine.UI.Button>()) tutorialScreen.transform.GetChild(i).GetComponent<UnityEngine.UI.Button>().enabled = true;
        }
        tutorialScreen.GetComponent<UnityEngine.UI.Image>().enabled = true;
    }
    public void CloseTutorial()
    {
        GameObject tutorialScreen = GameObject.Find("TutorialScreen");
        for(int i = 0; i < tutorialScreen.transform.childCount; i++)
        {
            tutorialScreen.transform.GetChild(i).GetComponent<UnityEngine.UI.Image>().enabled = false;
            if(tutorialScreen.transform.GetChild(i).GetComponent<UnityEngine.UI.Button>()) tutorialScreen.transform.GetChild(i).GetComponent<UnityEngine.UI.Button>().enabled = false;
        }
        tutorialScreen.GetComponent<UnityEngine.UI.Image>().enabled = false;
    }

}
