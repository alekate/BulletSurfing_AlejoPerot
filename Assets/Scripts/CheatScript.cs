using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CheatScript : MonoBehaviour
{
    public static CheatScript instance;

    public bool cheatModeIsActive = false;
    [SerializeField] private GameObject cheatText;
    [SerializeField] private NewSkateMovement skateMovement;
    [SerializeField] private List<string> levelSceneNames = new List<string>() { "MainMenu", "Level1" ,"Level2" };

    private string inputBuffer = string.Empty;
    private Dictionary<string, Action> cheatCodes;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        cheatCodes = new Dictionary<string, Action>()
        {
            { "CHEATON", ActivateCheatMode },
            { "CHEATOFF", DeactivateCheatMode },
        };
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        RefreshReferences();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshReferences();
    }

    private void RefreshReferences()
    {
        skateMovement = FindFirstObjectByType<NewSkateMovement>();
        UpdateCheatUI();
    }

    private void Update()
    {
        ReadCheatInput();

        if (!cheatModeIsActive) return;

        if (skateMovement != null && Input.GetKeyDown(KeyCode.K))
        {
            skateMovement.ToggleNoClip();
        }

        CheckLevelWarpInput();
    }

    private void CheckLevelWarpInput()
    {
        int maxCount = Mathf.Min(levelSceneNames.Count, 9);

        for (int i = 0; i < maxCount; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                string targetScene = levelSceneNames[i];
                if (!string.IsNullOrEmpty(targetScene))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(targetScene);
                }
                break;
            }
        }
    }

    private void ActivateCheatMode()
    {
        cheatModeIsActive = true;
        UpdateCheatUI();
    }

    private void DeactivateCheatMode()
    {
        cheatModeIsActive = false;

        if (skateMovement != null && skateMovement.isNoClip)
        {
            skateMovement.ToggleNoClip();
        }

        UpdateCheatUI();
    }

    private void UpdateCheatUI()
    {
        if (cheatText != null)
        {
            cheatText.SetActive(cheatModeIsActive && skateMovement != null);
        }
    }

    private void ReadCheatInput()
    {
        if (string.IsNullOrEmpty(Input.inputString)) return;

        foreach (char c in Input.inputString)
        {
            if (!char.IsLetterOrDigit(c)) continue;

            inputBuffer += char.ToUpper(c);

            if (inputBuffer.Length > 30)
            {
                inputBuffer = inputBuffer.Substring(inputBuffer.Length - 30);
            }

            foreach (var code in cheatCodes)
            {
                if (inputBuffer.EndsWith(code.Key))
                {
                    code.Value.Invoke();
                    Debug.Log($"Cheat code {code.Key} activated.");
                    inputBuffer = string.Empty;
                    break;
                }
            }
        }
    }
}