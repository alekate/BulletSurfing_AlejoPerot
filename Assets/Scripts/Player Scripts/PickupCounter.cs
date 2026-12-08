using UnityEngine;

public class PickupCounter : MonoBehaviour
{
    public int currentPickups;
    public int allPickups;
    [SerializeField] private UIController UIController;

    private bool hasFinished = false;

    void Start()
    {
        GameObject[] pickups = GameObject.FindGameObjectsWithTag("Pickup");
        allPickups = pickups.Length;
        currentPickups = 0;
    }

    private void Update()
    {
        PickedUpAllPickups();
    }

    public void PickedUpAllPickups()
    {
        if (!hasFinished && allPickups > 0 && currentPickups >= allPickups)
        {
            hasFinished = true;
            if (UIController != null)
            {
                UIController.FinishGameUI();
            }
        }
    }
}