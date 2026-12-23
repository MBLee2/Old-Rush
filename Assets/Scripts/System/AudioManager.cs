using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework.Constraints;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    [Header("Audio Clips")]
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip toggle;
    [SerializeField] private AudioClip hitSoftSound;
    [SerializeField] private AudioClip hitHardSound;
    [SerializeField] private AudioClip explosion;
    [SerializeField] private AudioClip alertSound;
    [SerializeField] private AudioClip caughtSound;
    [SerializeField] private AudioClip boingSound;
    [SerializeField] private AudioClip keySound;
    [SerializeField] private AudioClip doorSound;
    [SerializeField] private AudioClip zoomSound;
    [SerializeField] private AudioClip[] squeakSounds;
    [SerializeField] private AudioClip heartRateSound;
    [SerializeField] private AudioClip highHeartRateSound;
    [SerializeField] private AudioClip crashSound;
    [SerializeField] private AudioClip heartAttackSound;
    [SerializeField] private AudioSource playerWheelsSource;
    [SerializeField] private AudioClip winSound;
    [SerializeField] private AudioClip loseSound;
    [SerializeField] private AudioSource UIAudioSource;
    [SerializeField] private AudioSource playerSFXSource;
    [Header("Audio Pooling")]
    [SerializeField] private GameObject audioSourceObject;
    [SerializeField] private int defaultPoolSize = 5;
    [SerializeField] private int maxSources = 15;
    public bool poolBuilt = false;
    [Header("Music")]
    [SerializeField] public AudioSource menuBGM;
    [SerializeField] private AudioSource gameBGM;
    [SerializeField] private AudioSource safeBGM;
    [SerializeField] AudioMixerSnapshot menuSnapshot;
    [SerializeField] AudioMixerSnapshot safeSnapshot;
    [SerializeField] AudioMixerSnapshot gameSnapshot;
    [SerializeField] AudioMixerSnapshot menuMute;
    [SerializeField] AudioMixerSnapshot safeMute;
    [SerializeField] AudioMixerSnapshot gameMute;
    [SerializeField] float transitionTime;

    private List<AudioSource> sourcePool = new List<AudioSource>();
    private List<float> sourcePriorities = new List<float>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            sourcePool.Clear();
            StartCoroutine(CreateAudioSources(defaultPoolSize));
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetupAudio()
    {
        StartCoroutine(PlayBPMMonitor());
    }

    private IEnumerator CreateAudioSources(int num)
    {
        for(int i = 0; i < num; i++)
        {
            GameObject obj = Instantiate(audioSourceObject);
            obj.SetActive(false);
            obj.name = "Source " + (sourcePool.Count + 1);
            obj.transform.parent = this.gameObject.transform;
            AudioSource objSource = obj.GetComponent<AudioSource>();
            sourcePool.Add(objSource);
            sourcePriorities.Add(0);
            yield return new WaitForSeconds(0.1f);
        }
        poolBuilt = true;
    }

    public AudioSource RequestSource(float priority)
    {
        if (poolBuilt)
        {
            float minPrior = Mathf.Infinity;
            AudioSource minSource = null;
            for(int i = 0; i < sourcePool.Count; i++)
            {
                AudioSource source = sourcePool[i];
                if (!source.gameObject.activeInHierarchy)
                {
                    source.gameObject.SetActive(true);
                    return source;
                }

                if(sourcePriorities[i] < minPrior)
                {
                    minPrior = sourcePriorities[i];
                    minSource = source;
                }
            }
            
            if(sourcePool.Count < maxSources)
            {
                GameObject obj = Instantiate(audioSourceObject);
                obj.name = "Source " + (sourcePool.Count + 1);
                AudioSource objSource = obj.GetComponent<AudioSource>();
                sourcePool.Add(objSource);
                sourcePriorities.Add(0);
                return objSource;
            }

            if(priority > minPrior)
            {
                return minSource;
            }
            
        }
        return null;
    }

    private void DespawnSource(AudioSource source)
    {
        source.Stop();
        source.gameObject.SetActive(false);
    }

    private IEnumerator DespawnOnceDone(AudioSource source)
    {
        yield return new WaitUntil(() => !source.isPlaying);
        DespawnSource(source);
    }

    public void Play3DSound(Vector3 pos, float volume, AudioClip clip, float priortity = 10)
    {
        if(sourcePool.Count >= defaultPoolSize)
        {
            AudioSource audio = RequestSource(priortity);
            if (audio)
            {
                audio.gameObject.transform.position = pos;
                audio.volume = volume;
                audio.PlayOneShot(clip);
                StartCoroutine(DespawnOnceDone(audio));
            }
        }
        
    }


    public void PlayHitSoftSound(Vector3 pos, float volume)
    {
        Play3DSound(pos, volume, hitSoftSound, 20 * volume);
    }
    public void PlayHitHardSound(Vector3 pos, float volume)
    {
        Play3DSound(pos, volume, hitHardSound, 20 * volume);
    }
    public void Explode(Vector3 pos, float volume)
    {
        Play3DSound(pos, volume, explosion, 20 * volume);
    }

    public void PlayNurseAlert(Vector3 pos)
    {
        Play3DSound(pos, 1f, alertSound, 100);
    }

    public void PlayNurseCaught()
    {
        playerSFXSource.PlayOneShot(caughtSound);
    }

    public void PlayNurseBoing(Vector3 pos, float volume)
    {
        Play3DSound(pos, volume, boingSound, 150);
    }

    public void PlayHeartAttack()
    {
        playerSFXSource.PlayOneShot(heartAttackSound);
    }
    public void PlayZoom()
    {
        playerSFXSource.PlayOneShot(zoomSound);
    }
    public void PlayCrash()
    {
         playerSFXSource.PlayOneShot(crashSound);
    }
    public void PlayWinSound()
    {
        UIAudioSource.PlayOneShot(winSound);
    }

    public void PlayLoseSound()
    {
        UIAudioSource.PlayOneShot(loseSound);
    }

    public void PlayKeyGrab()
    {
        playerSFXSource.PlayOneShot(keySound);
    }

    public void PlayDoorOpen(Vector3 pos)
    {
        Play3DSound(pos, 1f, doorSound, 100);
    }

    public void PlayButtonClick()
    {
        UIAudioSource.PlayOneShot(buttonClick);
    }
    public void PlayButtonOver()
    {
        UIAudioSource.PlayOneShot(toggle);
    }

    public void StartPlayerMovement()
    {
        playerWheelsSource.Play();   
    }

    public void EndPlayerMovement()
    {
        playerWheelsSource.Stop();   
    }

    public void UpdateMovement(float speed)
    {
        playerWheelsSource.volume = speed / 10f;
    }

    public void PlaySqueak()
    {
        playerSFXSource.PlayOneShot(squeakSounds[Random.Range(0, squeakSounds.Length)], 0.25f);
    }

    public void PlayMenuBGM()
    {
        CrossFade(gameMute);
        CrossFade(safeMute);
        float temp = menuBGM.volume;
        menuBGM.volume = 0;
        menuBGM.Play();
        menuBGM.volume = temp;
        CrossFade(menuSnapshot);
    }

    public void PlayGameBGM()
    {
        CrossFade(menuMute);
        CrossFade(safeMute);
        CrossFade(gameSnapshot);
    }
    public void PlaySafeRoomBGM()
    {
        CrossFade(menuMute);
        CrossFade(gameMute);
        CrossFade(safeSnapshot);
    }

    private void CrossFade(AudioMixerSnapshot target)
    {
        target.TransitionTo(transitionTime);
    }

    private IEnumerator PlayBPMMonitor()
    {
        float lastBeep = Time.time;
        while (true)
        {
            if (GameManager.Instance)
            {
                float dangerScale = Mathf.Clamp(GameManager.Instance.bpm - 70 + 10f * GameManager.Instance.chasingNumber, 0.01f, 1000);
                float beepTime = Mathf.Clamp(45f / dangerScale, 0, Mathf.Infinity);
                if(Time.time - lastBeep > beepTime)
                {
                    if(dangerScale > 15)
                    {
                        PlayHighHeartRate(Mathf.Clamp((dangerScale - 15)/8f + (1/6f), 1/6, 1));
                        lastBeep = Time.time;
                    } else if(dangerScale > 0)
                    {
                        PlayHeartRate(Mathf.Clamp(dangerScale / 15, 0, 1));
                        lastBeep = Time.time;
                    }
                }
                gameBGM.volume = -0.1f * (dangerScale / 70) + 0.1f;
                yield return new WaitForFixedUpdate();
            }
        }
    }

    public void PlayHeartRate(float volume)
    {
        playerSFXSource.PlayOneShot(heartRateSound, volume);
    }

    public void PlayHighHeartRate(float volume)
    {
        playerSFXSource.PlayOneShot(highHeartRateSound, volume);
    }

    public void StopAllSounds()
    {
        UIAudioSource.Stop();
        playerWheelsSource.Stop();
        playerSFXSource.Stop();
        StopAllCoroutines();
        foreach(AudioSource source in sourcePool)
        {
            DespawnSource(source);
        }
    }

    public bool HaveSources()
    {
        return RequestSource(1) != null;
    }
}
