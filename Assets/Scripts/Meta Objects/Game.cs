using System.Collections;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum debugMode { ON, OFF }

public enum gameState { PLAYING, PAUSED, OVER }

public class Game : MonoBehaviour
{
    //STATISTICS
    [Header("Statistics")]
    private debugMode debug = debugMode.OFF;
    public gameState state;
    [SerializeField] private Transform playerSpawnTransform;
    [SerializeField] private Transform specimen9SpawnTransform;
    public float timer = 0.0f;
    public int hitsTaken = 0;
    private float disruptionTimer = 10.0f;
    private float splashEffectTimer = 1.0f;
    private float splashEffectTimerThreshold = 1.0f;
    private bool GameOverStateTriggered = false;

    //META OBJECTS
    [Header("Meta Objects")]
    public SceneController SC;
    public CameraController CC;
    public PlayerHealthManager PHM;
    public PlayerStaminaManager PSM;
    public TimerRenderer TR;
    public VictoryTransition VictoryTransition;
    public Static staticEffect;
    public BloodDrip bloodDripEffect;
    public TakeTheDead takeTheDeadEffect;
    public HitIndicator hitIndicatorEffect;

    [Header("Canvas Objects")]
    public Canvas GUICanvas;
    public Animator GameOverCanvas;
    public TMP_Text VictoryText;
    public TMP_Text FailureText;
    public TMP_Text TimeLabel;
    public TMP_Text ClearTime;
    public TMP_Text HitsTakenLabel;
    public TMP_Text HitsTakenValue;
    public TMP_Text RankLabel;
    public Animator RLOAnimator;
    public TMP_Text RankLetter;
    public Canvas GameOverButtons;
    public GameObject PauseButton;
    public Canvas PauseCanvas;
    public GameObject GameOverFailureSplashScreen;
    public GameObject TTDGameOverSplashEffect;
    public GameObject ceilingCrumbleParticleEffect;
    public GameObject TTDGameOverSplashEffectResetPoint;

    [Header("Pause Screen Elements")]
    public GameObject DefaultButtons;
    public GameObject SoundSettingsButtons;

    [Header("Music Tracks")]
    [SerializeField] private AudioClip bossMusic;

    //PREFABS AND INSTANCES
    [Header("Prefabs")]
    public GameObject playerCharacterPrefab;
    public GameObject playerCharacter;
    public GameObject volleyOrbPrefab;
    public GameObject ceilingProjectilePrefab;
    public GameObject handWavePrefab;
    public GameObject bodyPillarPrefab;
    public GameObject minionPrefab;
    public GameObject specimen9Prefab;
    public GameObject ceilingCrumbleParticleEffectPrefab;
    
    private Player playerScript;
    private Specimen_9 specimen9Script;
    private Rigidbody2D TTDOverlayRigidbody; 
    //private GameObject pauseScreen;

    void Start()
    {
        SC = GameObject.Find("Scene_Controller").GetComponent<SceneController>();
        CC = GameObject.Find("Main_Camera").GetComponent<CameraController>();
        PHM = GameObject.Find("PlayerHealthBar").GetComponent<PlayerHealthManager>();
        PSM = GameObject.Find("PlayerStaminaBar").GetComponent<PlayerStaminaManager>();
        TTDOverlayRigidbody = TTDGameOverSplashEffect.GetComponent<Rigidbody2D>();

        SpawnPlayer();
        PHM.InitializeWithPlayer();
        PSM.InitializeWithPlayer();
        SpawnSpecimen9();
        
        VictoryText.enabled = false;
        FailureText.enabled = false;
        TimeLabel.enabled = false;
        ClearTime.enabled = false;
        HitsTakenLabel.enabled = false;
        HitsTakenValue.enabled = false;
        RankLabel.enabled = false;
        RankLetter.enabled = false;
        GameOverButtons.enabled = false;
        PauseCanvas.enabled = false;
        GameOverFailureSplashScreen.SetActive(false);

        SoundManager.Instance.PlayMusic(bossMusic);
    }

    void Update()
    {
        // DO NOT UNCOMMENT; RESERVED FOR TESTING PURPOSES
        // if(Input.GetKeyDown(KeyCode.LeftShift))
        // {
        //     if(debug == debugMode.OFF) 
        //     { 
        //         debug = debugMode.ON;
        //         Debug.Log("Debug Mode ON");
        //     }
        //     else if (debug == debugMode.ON)
        //     { 
        //         debug = debugMode.OFF; 
        //         Debug.Log("Debug Mode OFF");
        //     }
        // }
        
        if(debug == debugMode.ON)
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                //Instantiate(volleyOrbPrefab, new Vector3(10, 0, -2), Quaternion.identity);
                if(playerScript.infHealth)
                {
                    playerScript.infHealth = false;
                    Debug.Log("inf Health OFF");
                }
                else
                {
                    playerScript.infHealth = true;
                    Debug.Log("inf Health ON");
                }
            }
            if(Input.GetKeyDown(KeyCode.W))
            {
                //Instantiate(ceilingProjectilePrefab, new Vector3(playerCharacter.transform.position.x, 6, -2), Quaternion.identity);
                //Debug.Log("Blood Drip Disruption Activated");
                //bloodDripEffect.animator.SetTrigger("begin");
                Debug.Log("Specimen 9 HP Halved");
                specimen9Script.HP /= 2;
            }
            if(Input.GetKeyDown(KeyCode.E))
            {
                //Instantiate(minionPrefab, new Vector3(10, 0, -1), Quaternion.identity);
                Debug.Log("Take The Dead Disruption Activated");
                takeTheDeadEffect.activeTimer = 5.0f;
            }
            if(Input.GetKeyDown(KeyCode.R))
            {
                //Instantiate(handWavePrefab, new Vector3(playerCharacter.transform.position.x, playerCharacter.transform.position.y - 2.1f, -1.0f), Quaternion.identity);
                Debug.Log("Victory Transition Activated");
                StartCoroutine(PlayVictoryTransition());
            }
            if(Input.GetKeyDown(KeyCode.T))
            {
                //Instantiate(bodyPillarPrefab, new Vector3(playerCharacter.transform.position.x, 0, -2), Quaternion.identity);
                Debug.Log("Hit Indicator Activated");
                hitIndicatorEffect.animator.SetTrigger("begin");
            }
            if(Input.GetKeyDown(KeyCode.Y))
            {
                //Instantiate(bodyPillarPrefab, new Vector3(playerCharacter.transform.position.x, 0, -2), Quaternion.identity);
                Debug.Log("Camera Shake Triggered");
                CC.StartCameraShake(2f, 0.05f);
            }
        }

        if(specimen9Script.HP <= 0 || playerScript.GetHP() <= 0)
        {
            state = gameState.OVER;
        }

        if(state == gameState.PAUSED)
        {
            if (Input.GetKeyDown(KeyCode.Escape) )
            {
                OnResumeButton();
            }
        }

        if(state == gameState.PLAYING)
        {
            Time.timeScale = 1;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnPauseButton();
            }
            timer += Time.deltaTime;
            if(!specimen9Script.isStunned)
            {
                disruptionTimer -= Time.deltaTime;
            }
            if(disruptionTimer < 0)
            {
                int randomDisruption = Random.Range(0, 2);
                switch(randomDisruption)
                {
                    case 0:
                        //Debug.Log("Static Disruption Activated");
                        staticEffect.activeTimer = Random.Range(4.0f, 8.0f);
                        break;
                    case 1:
                        //Debug.Log("Blood Drip Disruption Activated");
                        bloodDripEffect.animator.SetTrigger("begin");
                        break;
                    case 2:
                        //Debug.Log("Take The Dead Disruption Activated");
                        takeTheDeadEffect.activeTimer = Random.Range(4.0f, 8.0f);
                        break;
                }

                if(specimen9Script.HP < specimen9Script.maxHP * 0.5f)
                {
                    disruptionTimer = Random.Range(4.0f, 10.0f); 
                } else
                {
                    disruptionTimer = Random.Range(8.0f, 17.0f); 
                }
            }
        }

        if(state == gameState.OVER)
        {
            if(!GameOverStateTriggered)
            {
                SoundManager.Instance.StopMusic();
                if(playerScript.GetHP() <= 0)
                {
                    PauseButton.SetActive(false);
                    GUICanvas.enabled = false;
                    playerScript.SetMovementLocked(true);
                    GameOverFailureSplashScreen.SetActive(true);
                    PlayFailureEffects();
                    StartCoroutine(PlayFailureTransition());
                } else
                {
                    PauseButton.SetActive(false);
                    GUICanvas.enabled = false;
                    playerScript.SetMovementLocked(true);
                    RankLetter.SetText(AssessRank(playerScript.GetHitsTaken()));
                    StartCoroutine(PlayVictoryTransition());
                }
                GameOverStateTriggered = true;
                Debug.Log("Game Over state triggered.");
            } else
            {
                if(TTDGameOverSplashEffect.transform.position.y < TTDGameOverSplashEffectResetPoint.transform.position.y)
                {
                    TTDGameOverSplashEffect.transform.position = new Vector3(TTDGameOverSplashEffect.transform.position.x, 1f, TTDGameOverSplashEffect.transform.position.z);
                }
                Debug.Log("Game Over state has already triggered.");
            }
        }
    }

    private void SpawnPlayer()
    {
        playerCharacter = Instantiate(playerCharacterPrefab, playerSpawnTransform.position, Quaternion.identity);
        playerScript = playerCharacter.GetComponent<Player>();
        CC.target = playerCharacter.transform;
    }

    private void SpawnSpecimen9()
    {
        GameObject specimen9 = Instantiate(specimen9Prefab, specimen9SpawnTransform.position, Quaternion.identity);
        specimen9Script = specimen9.GetComponent<Specimen_9>();
    }

    public void OnPlayAgainButton()
    {
        Time.timeScale = 1;
        GUICanvas.enabled = false;
        PauseCanvas.enabled = false;
        VictoryText.enabled = false;
        GameOverButtons.enabled = false;
        SC.ReloadCurrentScene();
        SoundManager.Instance.StopMusic();
        SoundManager.Instance.PlaySfx("blip_2");
    }

    public void OnMainMenuButton()
    {
        Time.timeScale = 1;
        GUICanvas.enabled = false;
        PauseCanvas.enabled = false;
        VictoryText.enabled = false;
        GameOverButtons.enabled = false;
        PlayerPrefs.SetInt("HardModeEnabled", 0);
        SC.LoadFirstScene();
        SoundManager.Instance.StopMusic();
        SoundManager.Instance.PlaySfx("blip_2");
    }

    public void OnPauseButton()
    {
        PauseButton.SetActive(false);

        GUICanvas.enabled = false;
        PauseCanvas.enabled = true;
        DefaultButtons.SetActive(true);
        SoundSettingsButtons.SetActive(false);

        playerScript.movementLocked = true;
        Time.timeScale = 0;
        state = gameState.PAUSED;
        SoundManager.Instance.PlaySfx("blip_2");
    }

    public void OnResumeButton()
    {
        PauseButton.SetActive(true);

        GUICanvas.enabled = true;
        DefaultButtons.SetActive(false);
        SoundSettingsButtons.SetActive(false);
        PauseCanvas.enabled = false;

        playerScript.movementLocked = false;
        Time.timeScale = 1;
        state = gameState.PLAYING;
        SoundManager.Instance.PlaySfx("blip_2");
    }

    public void OnSoundSettingsButton()
    {
        DefaultButtons.SetActive(false);
        SoundSettingsButtons.SetActive(true);
        SoundManager.Instance.PlaySfx("blip_2");
    }

    public void OnBackButton()
    {
        SoundSettingsButtons.SetActive(false);
        DefaultButtons.SetActive(true);
        SoundManager.Instance.PlaySfx("blip_2");
    }

    public string CalculateClearTime(float time)
    {
        int minutes = (int)(time / 60f);
        if(minutes > 99) { minutes = 99; }
        int seconds = (int)(time % 60f);
        string final_str = "";
        if(minutes < 10){ final_str += "0" + minutes.ToString(); } else { final_str += minutes.ToString(); }
        final_str += ":";
        if(seconds < 10){ final_str += "0" + seconds.ToString(); } else { final_str += seconds.ToString(); }
        return final_str;
    }

    private string AssessRank(int hitsTaken)
    {
        string assignedRank;
        if (hitsTaken <= 0)
        {
            assignedRank = "S";
        } else if (hitsTaken <= 3)
        {
            assignedRank = "A";
        } else if (hitsTaken <= 7)
        {
            assignedRank = "B";
        } else if (hitsTaken <= 14)
        {
            assignedRank = "C";
        } else
        {
            assignedRank = "D";
        }
        return assignedRank;
    }

    private IEnumerator PlayVictoryTransition()
    {
        yield return new WaitForSeconds(5.0f);
        CC.StartCameraShake(6f, 0.05f);
        ceilingCrumbleParticleEffect = Instantiate(ceilingCrumbleParticleEffectPrefab, new Vector3(CC.currentX, CC.currentY + 5f, -9f), Quaternion.identity);
        playerScript.LookUpAnim();
        StartCoroutine(PlayRumbleSFX());
        yield return new WaitForSeconds(5.0f);
        VictoryTransition.animator.SetTrigger("begin");

        //Show Victory Screen Assest
        yield return new WaitForSeconds(3.0f);
        VictoryText.enabled = true;
        if(PlayerPrefs.GetInt("HardModeEnabled") == 1)
        {
            VictoryText.SetText("YOU ROCK!");
        }
        SoundManager.Instance.PlaySfx("blip_1");
        yield return new WaitForSeconds(1.0f);
        TimeLabel.enabled = true;
        SoundManager.Instance.PlaySfx("blip_1");
        yield return new WaitForSeconds(1.0f);
        ClearTime.enabled = true;
        ClearTime.text = CalculateClearTime(timer);
        SoundManager.Instance.PlaySfx("blip_1");
        yield return new WaitForSeconds(1.0f);
        HitsTakenLabel.enabled = true;
        SoundManager.Instance.PlaySfx("blip_1");
        yield return new WaitForSeconds(1.0f);
        HitsTakenValue.enabled = true;
        HitsTakenValue.text = playerScript.GetHitsTaken().ToString();
        SoundManager.Instance.PlaySfx("blip_1");
        yield return new WaitForSeconds(1.0f);
        RankLabel.enabled = true;
        SoundManager.Instance.PlaySfx("blip_1");
        yield return new WaitForSeconds(1.0f);
        RankLetter.enabled = true;
        SoundManager.Instance.PlaySfx("blip_1");
        if(RankLetter.text == "C")
        {
            RankLetter.faceColor = new Color(0.8415094f, 0.4460191f, 0.1444856f, 1.0f);
        } else if (RankLetter.text == "B")
        {
            RankLetter.faceColor = new Color(0.7056604f, 0.7056604f, 0.7056604f, 1.0f);
        } else if (RankLetter.text == "A")
        {
            RankLetter.faceColor = new Color(0.9924528f, 0.843533f, 0.1778924f, 1.0f);
        } else if (RankLetter.text == "S")
        {
            RLOAnimator.SetTrigger("begin");
        } else
        {
            RankLetter.faceColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        }

        //Show Game Over Buttons
        yield return new WaitForSeconds(3.0f);
        GameOverButtons.enabled = true;
    }

    private IEnumerator PlayFailureTransition()
    {
        StartCoroutine(EnableFailureSFX());
        yield return new WaitForSeconds(8.0f);
        GameOverCanvas.SetTrigger("begin");
        yield return new WaitForSeconds(1.0f);
        FailureText.enabled = true;

        //Show Game Over Buttons
        yield return new WaitForSeconds(3.0f);
        GameOverButtons.enabled = true;
    }

    private IEnumerator PlayRumbleSFX()
    {
        for (int i = 0; i < 5; i++)
        {
            SoundManager.Instance.PlaySfx("rumble");
            yield return new WaitForSeconds(1.0f);
        }
    }

    private IEnumerator EnableFailureSFX()
    {
        while(true)
        {
            SoundManager.Instance.PlaySfx("failure_sfx_1");
            yield return new WaitForSeconds(0.5f);
            SoundManager.Instance.PlaySfx("specimen9_laugh");
            yield return new WaitForSeconds(1.0f);
        }
    }

    private void PlayFailureEffects()
    {
        //Play Game Over Animation
        TTDOverlayRigidbody.velocity = new Vector2(0f, -1f);
        splashEffectTimer += Time.deltaTime;
        if(splashEffectTimer >= splashEffectTimerThreshold)
        {
            hitIndicatorEffect.animator.SetTrigger("begin");
            splashEffectTimer = 0.0f;
        }
    }
}
