using Discord.Sdk;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms;

[System.Serializable]
public struct SceneDiscordInfo
{
    public string unitySceneName; // Exact scene name in Unity (e.g., Level1)
    public string displayName;    // Name shown on Discord (e.g., In the Skatepark)
    public string defaultState;   // Subtitle text (e.g., Skating fast and kicking ass)
    public bool showPickups;      // Enable only on playable levels
    public bool showBestTime;     // Show best time for this level if a record exists
}

public class DiscordManager : MonoBehaviour
{
    public static DiscordManager instance;

    [Header("Discord Config")]
    [SerializeField] private ulong applicationID = 1574524361782726676;
    [SerializeField] private string largeImageKey = "BulletsurfingLogo";
    [SerializeField] private string largeImageText = "A First Person Skating";

    [Header("Best Time Config")]
    [SerializeField] private string bestTimeKeyPrefix = "BestTime_";

    [Header("Level Name Buffer")]
    [SerializeField]
    private List<SceneDiscordInfo> sceneNames = new List<SceneDiscordInfo>()
    {
        new SceneDiscordInfo { unitySceneName = "MainMenu", displayName = "Main Menu",          defaultState = "Greasing up the bearings",      showPickups = false, showBestTime = false },
        new SceneDiscordInfo { unitySceneName = "Level1",   displayName = "In the Skatepark",   defaultState = "Skating fast and kicking ass",  showPickups = true,  showBestTime = true  },
        new SceneDiscordInfo { unitySceneName = "Credits",  displayName = "Viewing Credits B)", defaultState = "",                              showPickups = false, showBestTime = false }
    };

    [Header("Fallback (if a scene is not in the list)")]
    [SerializeField] private string fallbackDetails = "Playing";
    [SerializeField] private string fallbackState = "Skating";

    private Discord.Sdk.Client client;
    private ulong startTimestamp;
    private PickupCounter pickupCounter;
    private float updateTimer;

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
    }

    private void Start()
    {
        client = new Discord.Sdk.Client();
        client.SetApplicationId(applicationID);

        startTimestamp = (ulong)System.DateTimeOffset.Now.ToUnixTimeSeconds();

        SceneManager.sceneLoaded += OnSceneLoaded;
        RefreshSceneReferences();
        UpdateActivity();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneReferences();
        UpdateActivity();
    }

    private void RefreshSceneReferences()
    {
        pickupCounter = FindFirstObjectByType<PickupCounter>();
    }

    private void Update()
    {
        if (client == null) return;

        updateTimer += Time.deltaTime;
        if (updateTimer >= 2f)
        {
            updateTimer = 0f;
            UpdateActivity();
        }
    }

    public void UpdateActivity()
    {
        if (client == null) return;

        string currentScene = SceneManager.GetActiveScene().name;
        string detailsText = fallbackDetails;
        string stateText = fallbackState;
        bool shouldShowPickups = false;
        bool shouldShowBestTime = false;

        foreach (var info in sceneNames)
        {
            if (info.unitySceneName == currentScene)
            {
                detailsText = info.displayName;
                stateText = info.defaultState;
                shouldShowPickups = info.showPickups;
                shouldShowBestTime = info.showBestTime;
                break;
            }
        }

        List<string> statusParts = new List<string>();

        if (shouldShowPickups)
        {
            if (pickupCounter == null) RefreshSceneReferences();

            if (pickupCounter != null && pickupCounter.allPickups > 0)
            {
                statusParts.Add($"Pickups: {pickupCounter.currentPickups} / {pickupCounter.allPickups}");
            }
        }

        if (shouldShowBestTime)
        {
            float bestTime = PlayerPrefs.GetFloat(bestTimeKeyPrefix + currentScene, -1f);
            if (bestTime > 0f)
            {
                statusParts.Add($"Best: {FormatTime(bestTime)}");
            }
        }

        if (statusParts.Count > 0)
        {
            stateText = string.Join(" | ", statusParts);
        }

        Activity activity = new Activity();
        activity.SetType(ActivityTypes.Playing);
        activity.SetDetails(detailsText);
        activity.SetState(stateText);

        ActivityAssets assets = new ActivityAssets();
        assets.SetLargeImage(largeImageKey);
        assets.SetLargeText(largeImageText);
        activity.SetAssets(assets);

        ActivityTimestamps timestamps = new ActivityTimestamps();
        timestamps.SetStart(startTimestamp);
        activity.SetTimestamps(timestamps);

        client.UpdateRichPresence(activity, (ClientResult result) =>
        {
            if (!result.Successful())
            {
                Debug.LogWarning("Discord Rich Presence error: " + result.Error());
            }
        });
    }

    private string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60f);
        int milliseconds = Mathf.FloorToInt((timeInSeconds * 100f) % 100f);
        return $"{minutes:00}:{seconds:00}.{milliseconds:00}";
    }

    private void OnApplicationQuit()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (client != null)
        {
            client.Dispose();
            client = null;
        }
    }
}