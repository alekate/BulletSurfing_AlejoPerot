using UnityEngine;
using UnityEngine.InputSystem;

public class InputController : MonoBehaviour
{
    public NewSkateMovement skateMovement;
    public CameraMove cameraMove;
    public MenuController menuController;

    public static bool isOutlinePressed;
    private PlayerControls controls;

    private void Awake()
    {
        controls = new PlayerControls();

        controls.Gameplay.Jump.performed += ctx => { if (skateMovement != null) skateMovement.Jump(); };

        controls.Gameplay.Brake.started += ctx => { if (skateMovement != null) skateMovement.SetBrake(true); };
        controls.Gameplay.Brake.canceled += ctx => { if (skateMovement != null) skateMovement.SetBrake(false); };

        controls.Gameplay.FreeLook.started += ctx => { if (skateMovement != null) skateMovement.SetFreeLook(true); };
        controls.Gameplay.FreeLook.canceled += ctx => { if (skateMovement != null) skateMovement.SetFreeLook(false); };

        controls.Gameplay.Charge.started += ctx => { if (skateMovement != null) skateMovement.OnChargePressed(); };
        controls.Gameplay.Charge.canceled += ctx => { if (skateMovement != null) skateMovement.OnChargeReleased(); };

        controls.Gameplay.FastFall.started += ctx => { if (skateMovement != null) skateMovement.SetFastFall(true); };
        controls.Gameplay.FastFall.canceled += ctx => { if (skateMovement != null) skateMovement.SetFastFall(false); };

        controls.Gameplay.QuickTurn.performed += ctx => { if (cameraMove != null) cameraMove.QuickTurn180(); };

        controls.Gameplay.CheatWin.performed += ctx =>
        {
            Pickup[] allPickups = FindObjectsByType<Pickup>(FindObjectsSortMode.None);
            foreach (var p in allPickups) p.InstaWin();
        };
    }

    private void OnEnable() => controls.Enable();
    private void OnDisable() => controls.Disable();

    private void Start()
    {
        if (skateMovement == null) skateMovement = FindFirstObjectByType<NewSkateMovement>();
        if (cameraMove == null) cameraMove = FindFirstObjectByType<CameraMove>();
        if (menuController == null) menuController = FindFirstObjectByType<MenuController>();
    }

    void Update()
    {
        if ((menuController != null && menuController.isPaused) || (skateMovement != null && skateMovement.isFrozen))
        {
            if (cameraMove != null) cameraMove.inputDir = Vector2.zero;
            if (skateMovement != null)
            {
                skateMovement.SetBrake(false);
                skateMovement.SetFreeLook(false);
                skateMovement.SetFastFall(false);
            }
            return;
        }

        if (cameraMove != null)
        {
            cameraMove.inputDir = controls.Gameplay.Look.ReadValue<Vector2>();
            cameraMove.isUsingGamepad = controls.Gameplay.Look.activeControl?.device is Gamepad;
        }

        isOutlinePressed = controls.Gameplay.Outline.IsPressed();
    }
}
