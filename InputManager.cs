using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public InputActionAsset playerControls;

    private InputAction steerAction;
    private InputAction throttleAction;
    private InputAction brakeAction;
    private InputAction handbrakeAction;
    private InputAction carLookAction;

    public float SteerInput { get; private set; }
    public float ThrottleInput { get; private set; }
    public float BrakeInput { get; private set; }
    public float HandbrakeInput { get; private set; }
    public Vector2 CarLookInput { get; private set; }

    public static InputManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        steerAction = playerControls.FindActionMap("Vehicle").FindAction("Steer");
        throttleAction = playerControls.FindActionMap("Vehicle").FindAction("Throttle");
        brakeAction = playerControls.FindActionMap("Vehicle").FindAction("Brake");
        handbrakeAction = playerControls.FindActionMap("Vehicle").FindAction("Handbrake");
        carLookAction = playerControls.FindActionMap("Vehicle").FindAction("Look");

        steerAction.Enable();
        throttleAction.Enable();
        brakeAction.Enable();
        handbrakeAction.Enable();
        carLookAction.Enable();

        RegisterVehicleInputAction();
    }
    private void OnDestroy()
    {
        steerAction.Disable();
        throttleAction.Disable();
        brakeAction.Disable();
        handbrakeAction.Disable();
        carLookAction.Disable();
    }
    private void RegisterVehicleInputAction()
    {
        steerAction.performed += context => SteerInput = context.ReadValue<float>();
        steerAction.canceled += context => SteerInput = 0f;

        throttleAction.performed += context => ThrottleInput = context.ReadValue<float>();
        throttleAction.canceled += context => ThrottleInput = 0f;

        brakeAction.performed += context => BrakeInput = context.ReadValue<float>();
        brakeAction.canceled += context => BrakeInput = 0f;

        carLookAction.performed += context => CarLookInput = context.ReadValue<Vector2>();
        carLookAction.canceled += context => CarLookInput = Vector2.zero;

        handbrakeAction.performed += context => HandbrakeInput = context.ReadValue<float>();
        handbrakeAction.canceled += context => HandbrakeInput = 0f;
    }
    public void ChangeActionMap(string actionMap)
    {
        foreach (var playerActionMap in playerControls.actionMaps)
        {
            if (playerActionMap.name == "UI") { return; }

            if (playerActionMap.name == actionMap)
            {
                playerControls.FindActionMap(playerActionMap.name).Enable();
            }
            else
            {
                playerControls.FindActionMap(playerActionMap.name).Disable();
            }
        }
    }
}
