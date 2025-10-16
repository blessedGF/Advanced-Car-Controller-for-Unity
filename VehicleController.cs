using UnityEngine;

public class VehicleController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody vehicleRB;

    [SerializeField] private WheelCollider frontLeftWheelCollider;
    [SerializeField] private WheelCollider frontRightWheelCollider;
    [SerializeField] private WheelCollider rearLeftWheelCollider;
    [SerializeField] private WheelCollider rearRightWheelCollider;

    [SerializeField] private Transform centerOfMass;

    [SerializeField] private Transform frontLeftWheelMesh;
    [SerializeField] private Transform frontRightWheelMesh;
    [SerializeField] private Transform rearLeftWheelMesh;
    [SerializeField] private Transform rearRightWheelMesh;

    [SerializeField] private Transform steeringWheel;

    [Header("Settings")]
    [SerializeField] private float maxForwardSpeed = 100f;
    [SerializeField] private float maxReverseSpeed = 30f;
    [SerializeField] private float horsePower = 1000f;
    [SerializeField] private float brakePower = 2000f;
    [SerializeField] private float handbrakeForce = 3000f;
    [SerializeField] private float maxSteerAngle = 30f;
    [SerializeField] private float steeringSpeed = 5f;
    [SerializeField] private float stopThreshold = 1f;
    [SerializeField] private float decelerationSpeed = 0.5f;
    [SerializeField] private float maxSteeringWheelRotation = 360f;

    [Header("Drive Type")]
    public DriveTypes driveType = DriveTypes.RWD;

    [Header("Gearbox")]
    public AutomaticGears currentGear = AutomaticGears.Drive;

    [Header("Debug Info")]
    public bool stationary { get; private set; } = true;
    public float currentSpeed { get; private set; } = 0f;
    public float currentAccelerationValue { get; private set; } = 0f;
    public float currentBrakeValue { get; private set; } = 0f;
    public float currentSteerAngle { get; private set; } = 0f;
    public float targetSteerAngle { get; private set; } = 0f;
    public float FrontLeftWheelRPM { get; private set; } = 0f;
    public float FrontRightWheelRPM { get; private set; } = 0f;
    public float RearLeftWheelRPM { get; private set; } = 0f;
    public float RearRightWheelRPM { get; private set; } = 0f;
    public float speedFactor { get; private set; } = 0f;

    private bool handBrake;
    private Vector3[] lastWheelPositions;
    private Quaternion[] lastWheelRotations;
    private bool wheelsInitialized = false;
    private float[] inputValues;
    public WheelCollider[] wheels { get; private set; }

    private void Awake()
    {
        wheels = new WheelCollider[]
        {
            frontLeftWheelCollider,
            frontRightWheelCollider,
            rearLeftWheelCollider,
            rearRightWheelCollider,
        };

        lastWheelPositions = new Vector3[4];
        lastWheelRotations = new Quaternion[4];
        inputValues = new float[3];

        vehicleRB.centerOfMass = centerOfMass.localPosition;
    }
    private void InitializeWheelCache()
    {
        if (wheelsInitialized) return;

        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] != null)
            {
                wheels[i].GetWorldPose(out lastWheelPositions[i], out lastWheelRotations[i]);
            }
        }
        wheelsInitialized = true;
    }

    private void ProcessInput()
    {
        inputValues[0] = InputManager.Instance.ThrottleInput;
        inputValues[1] = InputManager.Instance.SteerInput;
        inputValues[2] = InputManager.Instance.HandbrakeInput;
    }
    private void Acceleration()
    {
        currentAccelerationValue = Mathf.Lerp(currentAccelerationValue, inputValues[0], Time.fixedDeltaTime * 5f);

        if (currentGear == AutomaticGears.Drive)
        {
            speedFactor = Mathf.InverseLerp(0, maxForwardSpeed, Mathf.Abs(currentSpeed));
            float currentMotorTorque = Mathf.Lerp(horsePower, horsePower * 0.3f, speedFactor);

            if (Mathf.Abs(currentAccelerationValue) > 0.01f && currentSpeed < maxForwardSpeed)
            {
                ApplyMotorTorque(currentMotorTorque * currentAccelerationValue);
            }
            else
            {
                ZeroMotorTorque();
            }
        }
        else if (currentGear == AutomaticGears.Reverse)
        {
            if (Mathf.Abs(currentAccelerationValue) > 0.01f && currentSpeed > -maxReverseSpeed)
            {
                float reversePower = horsePower * 0.7f;
                ApplyMotorTorque(-reversePower * Mathf.Abs(currentAccelerationValue));
            }
            else
            {
                ZeroMotorTorque();
            }
        }
    }

    private void ApplyMotorTorque(float torque)
    {
        switch (driveType)
        {
            case DriveTypes.RWD:
                rearLeftWheelCollider.motorTorque = torque;
                rearRightWheelCollider.motorTorque = torque;
                break;
            case DriveTypes.FWD:
                frontLeftWheelCollider.motorTorque = torque;
                frontRightWheelCollider.motorTorque = torque;
                break;
            case DriveTypes.AWD:
                float wheelTorque = torque * 0.5f;
                frontLeftWheelCollider.motorTorque = wheelTorque;
                frontRightWheelCollider.motorTorque = wheelTorque;
                rearLeftWheelCollider.motorTorque = wheelTorque;
                rearRightWheelCollider.motorTorque = wheelTorque;
                break;
        }
    }

    private void ZeroMotorTorque()
    {
        foreach (var wheel in wheels)
        {
            wheel.motorTorque = 0;
        }
    }

    private void Handbraking()
    {
        if (inputValues[2] > 0.1f)
        {
            handBrake = true;

            rearLeftWheelCollider.motorTorque = 0;
            rearRightWheelCollider.motorTorque = 0;
            rearLeftWheelCollider.brakeTorque = handbrakeForce;
            rearRightWheelCollider.brakeTorque = handbrakeForce;
        }
        else if (inputValues[2] < 0.1f)
        {
            handBrake = false;

            rearLeftWheelCollider.brakeTorque = 0;
            rearRightWheelCollider.brakeTorque = 0;
        }
    }

    private void Brake()
    {
        float brakeTorque = currentBrakeValue * brakePower;
        frontLeftWheelCollider.brakeTorque = brakeTorque;
        frontRightWheelCollider.brakeTorque = brakeTorque;

        if (!handBrake)
        {
            rearLeftWheelCollider.brakeTorque = brakeTorque * 0.7f;
            rearRightWheelCollider.brakeTorque = brakeTorque * 0.7f;
        }
    }

    private void Steering()
    {
        targetSteerAngle = inputValues[1] * maxSteerAngle;

        float adjustedSpeedFactor = Mathf.InverseLerp(20, maxForwardSpeed, Mathf.Abs(currentSpeed));
        float adjustedTurnAngle = targetSteerAngle * (1 - adjustedSpeedFactor);
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, adjustedTurnAngle, Time.fixedDeltaTime * steeringSpeed);

        frontLeftWheelCollider.steerAngle = currentSteerAngle;
        frontRightWheelCollider.steerAngle = currentSteerAngle;

        UpdateAllWheels();
    }

    private void UpdateAllWheels()
    {
        UpdateWheel(frontLeftWheelCollider, frontLeftWheelMesh, 0);
        UpdateWheel(frontRightWheelCollider, frontRightWheelMesh, 1);
        UpdateWheel(rearLeftWheelCollider, rearLeftWheelMesh, 2);
        UpdateWheel(rearRightWheelCollider, rearRightWheelMesh, 3);
    }

    private void Slowdown()
    {
        if (vehicleRB == null || vehicleRB.isKinematic) return;

        if (Mathf.Abs(currentAccelerationValue) < 0.01f && currentBrakeValue < 0.1f && !handBrake)
        {
            Vector3 currentVelocity = vehicleRB.linearVelocity;
            if (currentVelocity.magnitude > 0.1f)
            {
                vehicleRB.linearVelocity = Vector3.Lerp(currentVelocity,
                    currentVelocity * 0.95f, Time.fixedDeltaTime * decelerationSpeed);
            }
            else
            {
                vehicleRB.linearVelocity = Vector3.zero;
            }
        }
    }

    private void AutoChangeGear()
    {
        if (currentAccelerationValue < -0.1f)
        {
            if (currentSpeed > 0.5f)
            {
                currentBrakeValue = 1f;
            }
            else
            {
                currentGear = AutomaticGears.Reverse;
                currentBrakeValue = 0f;
            }
        }
        else if (currentAccelerationValue > 0.1f)
        {
            if (currentSpeed < -0.5f)
            {
                currentBrakeValue = 1f;
            }
            else
            {
                currentGear = AutomaticGears.Drive;
                currentBrakeValue = 0f;
            }
        }
        else
        {
            currentBrakeValue = Mathf.Lerp(currentBrakeValue, 0f, Time.fixedDeltaTime * 3f);
        }
    }

    private void FixedUpdate()
    {
        if (!wheelsInitialized)
        {
            InitializeWheelCache();
        }

        ProcessInput();
        AutoChangeGear();
        Acceleration();
        Steering();
        Handbraking();
        Brake();
        Slowdown();
        RotateSteeringWheel();

        stationary = CheckStationary();

        if (vehicleRB != null)
        {
            currentSpeed = Vector3.Dot(vehicleRB.transform.forward, vehicleRB.linearVelocity) * 3.6f;
        }

        CacheWheelRPM();
    }

    private bool CheckStationary()
    {
        foreach (var wheel in wheels)
        {
            if (Mathf.Abs(wheel.rpm) >= stopThreshold)
                return false;
        }
        return true;
    }

    private void CacheWheelRPM()
    {
        FrontLeftWheelRPM = frontLeftWheelCollider.rpm;
        FrontRightWheelRPM = frontRightWheelCollider.rpm;
        RearLeftWheelRPM = rearLeftWheelCollider.rpm;
        RearRightWheelRPM = rearRightWheelCollider.rpm;
    }

    private void UpdateWheel(WheelCollider col, Transform mesh, int index)
    {
        if (col == null || mesh == null) return;

        col.GetWorldPose(out Vector3 position, out Quaternion rotation);

        mesh.position = position;
        mesh.rotation = rotation * Quaternion.Euler(0f, 0f, 180f);
    }

    private void RotateSteeringWheel()
    {
        if (steeringWheel == null) return;

        float normalizedSteerAngle = currentSteerAngle / maxSteerAngle;
        float rotation = normalizedSteerAngle * -maxSteeringWheelRotation;

        steeringWheel.localRotation = Quaternion.Lerp(steeringWheel.localRotation,
            Quaternion.Euler(0f, rotation, 0f), Time.fixedDeltaTime * 8f);
    }

    public bool InAir()
    {
        foreach (WheelCollider wheel in wheels)
        {
            if (wheel.GetGroundHit(out _))
            {
                return false;
            }
        }
        return true;
    }
}

public enum DriveTypes { RWD, FWD, AWD }
public enum AutomaticGears { Drive, Reverse }