using System.Collections;
using UnityEngine;

public class Pickup : MonoBehaviour
{
    private PickupCounter pickupCounter;
    private FlashScreenEffect flashScreenEffect;
    private SoundController soundController;
    private Transform playerPos;

    private Outline outlineScript;
    private bool followPlayer = false;
    public bool hasBeenCollected = false;

    private void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            pickupCounter = player.GetComponent<PickupCounter>();
            playerPos = player.transform;
        }

        flashScreenEffect = FindFirstObjectByType<FlashScreenEffect>();
        soundController = FindFirstObjectByType<SoundController>();

        outlineScript = GetComponentInChildren<Outline>();
        if (outlineScript != null) outlineScript.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !hasBeenCollected)
        {
            hasBeenCollected = true;
            followPlayer = true;
            if (outlineScript != null) outlineScript.enabled = false;

            if (soundController != null) soundController.PickupSFX();
            if (flashScreenEffect != null) flashScreenEffect.WhiteScreenEffect();
            if (pickupCounter != null) pickupCounter.currentPickups++;
            StartCoroutine(FollowAndDestroy());
        }
    }

    private void Update()
    {
        if (outlineScript != null && !hasBeenCollected)
        {
            outlineScript.enabled = InputController.isOutlinePressed;
        }
    }

    private IEnumerator FollowAndDestroy()
    {
        float followDuration = 0.5f;
        float elapsedTime = 0f;

        while (elapsedTime < followDuration && playerPos != null)
        {
            transform.position = Vector3.Lerp(transform.position, playerPos.position, Time.deltaTime * 10f);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        Destroy(gameObject);
    }

    public void InstaWin()
    {
        if (CheatScript.instance != null && CheatScript.instance.cheatModeIsActive && !hasBeenCollected)
        {
            hasBeenCollected = true;
            followPlayer = true;
            if (outlineScript != null) outlineScript.enabled = false;
            if (pickupCounter != null) pickupCounter.currentPickups++;
            StartCoroutine(FollowAndDestroy());
        }
    }
}