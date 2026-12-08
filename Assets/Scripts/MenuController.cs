using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using EasyTransition;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MenuController : MonoBehaviour
{
    [SerializeField] private GameObject gameplayUI;
    [SerializeField] private GameObject pauseUI;
    [SerializeField] private TransitionSettings transition;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    [Header("Indicadores UI")]
    [SerializeField] private TextMeshProUGUI currentFpsText;

    [Header("Configuración Mouse")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TextMeshProUGUI sensitivityValueText;

    [Header("Menu Principal")]
    [SerializeField] private GameObject pressAnyButtonScreen;
    [SerializeField] private GameObject mainButtonsScreen;
    [SerializeField] private GameObject optionsScreen;

    [Header("Navegación Joystick")]
    [SerializeField] private GameObject primerBotonMenu;
    [SerializeField] private GameObject primerBotonOpciones; 

    public bool isPaused;
    private float duration = 1f;
    private float startScale = 1f;
    private Coroutine currentCoroutine;
    private Resolution[] resolutions;
    private float deltaTime = 0.0f;
    private string currentScene;
    private PlayerControls controls;
    private Coroutine selectCoroutine;
    private bool isTransitioning = false;
    private void Awake()
    {
        controls = new PlayerControls();
    }

    private void OnEnable() => controls.Enable();
    private void OnDisable() => controls.Disable();

    void Start()
    {
        resolutions = Screen.resolutions;
        currentScene = SceneManager.GetActiveScene().name;

        if (resolutionDropdown != null) SetupResolutionDropdown();

        if (sensitivitySlider != null)
        {
            float savedSens = PlayerPrefs.GetFloat("MouseSensitivity", 2.5f);
            sensitivitySlider.value = savedSens;
            UpdateSensitivityText(savedSens);

            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }

        switch (currentScene)
        {
            case "MainMenu":
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (pressAnyButtonScreen != null) pressAnyButtonScreen.SetActive(true);
                if (mainButtonsScreen != null) mainButtonsScreen.SetActive(false);
                break;
            case "Credits":
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                break;
            default:
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                break;
        }
    }

    public void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
        UpdateSensitivityText(value);

        CameraMove cam = FindFirstObjectByType<CameraMove>();
        if (cam != null)
        {
            cam.UpdateSensitivity();
        }
    }

    private void UpdateSensitivityText(float value)
    {
        if (sensitivityValueText != null)
        {
            sensitivityValueText.text = value.ToString("F0");
        }
    }

    void Update()
    {
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
        if (currentFpsText != null)
        {
            float fps = 1.0f / deltaTime;
            currentFpsText.text = "Framerate: " + fps.ToString("F0");
        }

        if (controls.Gameplay.AnyKey.WasPressedThisFrame()) HandleAnyKey();
        if (controls.Gameplay.Back.WasPressedThisFrame()) HandleCancel();
        if (controls.Gameplay.Pause.WasPressedThisFrame()) TogglePause();

        if (controls.Gameplay.Select.WasPressedThisFrame())
        {
            CountdownTimer timer = FindFirstObjectByType<CountdownTimer>();
            if (timer != null && timer.isGameOver)
            {
                if (timer.hasWon)
                {
                    if (currentScene == "Level1") LoadLevel2();
                    else LoadMainMenu();
                }
                else
                    RestartGame();
            }
        }
    }

    private void SelectButton(GameObject button)
    {
        if (selectCoroutine != null) StopCoroutine(selectCoroutine);
        selectCoroutine = StartCoroutine(SelectButtonNextFrame(button));
    }

    private IEnumerator SelectButtonNextFrame(GameObject button)
    {
        EventSystem.current.SetSelectedGameObject(null);
        yield return null;
        if (button != null && button.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(button);
        }
    }

    public void TogglePause()
    {
        if (currentScene == "MainMenu" || currentScene == "Credits") return;

        if (isPaused && optionsScreen != null && optionsScreen.activeSelf)
        {
            CloseOptions();
            return;
        }

        if (currentCoroutine != null) StopCoroutine(currentCoroutine);
        if (!isPaused) PauseGame();
        else ResumeGame();
    }

    public void HandleAnyKey()
    {
        if (currentScene != "MainMenu" && currentScene != "Credits") return;

        if (pressAnyButtonScreen != null && pressAnyButtonScreen.activeSelf)
        {
            pressAnyButtonScreen.SetActive(false);
            if (mainButtonsScreen != null) mainButtonsScreen.SetActive(true);
            SelectButton(primerBotonMenu);
        }
    }

    public void HandleCancel()
    {
        if (optionsScreen != null && optionsScreen.activeSelf)
        {
            CloseOptions();
            return;
        }

        if (currentScene == "MainMenu" || currentScene == "Credits")
        {
            if (mainButtonsScreen != null && mainButtonsScreen.activeSelf)
            {
                mainButtonsScreen.SetActive(false);
                if (pressAnyButtonScreen != null) pressAnyButtonScreen.SetActive(true);
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
        else if (isPaused)
        {
            ResumeGame();
        }
    }
    public void OpenOptions()
    {
        if (mainButtonsScreen != null) mainButtonsScreen.SetActive(false);
        if (optionsScreen != null) optionsScreen.SetActive(true);
        SelectButton(primerBotonOpciones);
    }

    public void CloseOptions()
    {
        if (optionsScreen != null) optionsScreen.SetActive(false);
        if (pauseUI != null && (isPaused || currentScene == "MainMenu")) pauseUI.SetActive(true);
        if (mainButtonsScreen != null) mainButtonsScreen.SetActive(true);
        SelectButton(primerBotonMenu);
    }

    public void PauseGame()
    {
        isPaused = true;
        if (gameplayUI != null) gameplayUI.SetActive(false);
        if (pauseUI != null) pauseUI.SetActive(true);
        if (mainButtonsScreen != null) mainButtonsScreen.SetActive(true);
        if (optionsScreen != null) optionsScreen.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        currentCoroutine = StartCoroutine(SlowDownTime());

        SelectButton(primerBotonMenu);
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (gameplayUI != null) gameplayUI.SetActive(true);
        if (pauseUI != null) pauseUI.SetActive(false);
        if (optionsScreen != null) optionsScreen.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        currentCoroutine = StartCoroutine(SpeedUpTime());

        EventSystem.current.SetSelectedGameObject(null);
    }

    private void LoadSceneWithTransition(string sceneName)
    {
        if (isTransitioning) return;
        isTransitioning = true;
        if (currentCoroutine != null) StopCoroutine(currentCoroutine);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        TransitionManager.Instance().Transition(sceneName, transition, 0f);
    }

    public void LoadGame() => LoadSceneWithTransition("Level1");
    public void LoadLevel2() => LoadSceneWithTransition("Level2");
    public void LoadMainMenu() => LoadSceneWithTransition("MainMenu");
    public void LoadCredits() => LoadSceneWithTransition("Credits");

    public void RestartGame()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        if (currentCoroutine != null) StopCoroutine(currentCoroutine);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        TransitionManager.Instance().Transition(SceneManager.GetActiveScene().buildIndex, transition, 0f);
    }

    public void QuitGame() { Application.Quit(); }

    private IEnumerator SlowDownTime()
    {
        float elapsed = 0f;
        while (Time.timeScale > 0.01f)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(startScale, 0f, elapsed / duration);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            yield return null;
        }
        Time.timeScale = 0f;
    }

    private IEnumerator SpeedUpTime()
    {
        float elapsed = 0f;
        while (Time.timeScale < 0.99f)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(0f, startScale, elapsed / duration);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            yield return null;
        }
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }

    public void SetResolution(int resolutionIndex) { Resolution resolution = resolutions[resolutionIndex]; Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen); }
    public void SetFullscreen(bool isFullscreen) { Screen.fullScreen = isFullscreen; }
    public void SetTargetFramerate(int targetFPS) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = targetFPS; }
    public void SetFramerateTo30() { SetTargetFramerate(30); }
    public void SetFramerateTo60() { SetTargetFramerate(60); }
    public void SetFramerateTo120() { SetTargetFramerate(120); }
    public void SetFramerateUnlimited() { SetTargetFramerate(-1); }

    private void SetupResolutionDropdown()
    {
        resolutionDropdown.ClearOptions();
        List<string> options = new List<string>();
        int currentResolutionIndex = 0;
        for (int i = 0; i < resolutions.Length; i++)
        {
            string option = resolutions[i].width + " x " + resolutions[i].height;
            options.Add(option);
            if (resolutions[i].width == Screen.currentResolution.width && resolutions[i].height == Screen.currentResolution.height) currentResolutionIndex = i;
        }
        resolutionDropdown.AddOptions(options);
        resolutionDropdown.value = currentResolutionIndex;
        resolutionDropdown.RefreshShownValue();
    }
}