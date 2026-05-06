using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reads device gyroscope / accelerometer input and translates it into planar
/// player movement. Supports:
///   • Auto-calibration on Start (captures the current device tilt as the
///     neutral pose, so the player can hold the phone at any comfortable
///     angle instead of flat-on-table).
///   • Manual recalibration via <see cref="Calibrate"/>.
///   • Reset-to-flat via <see cref="ResetCalibration"/> (zero offset, the
///     legacy lying-flat behaviour).
///   • Run-time tunable <see cref="Sensitivity"/> persisted across sessions
///     in PlayerPrefs.
///   • Editor keyboard fallback when no sensor is present.
/// </summary>
public class PlayerGyroMovement : MonoBehaviour
{
    /// <summary>Active instance (most recently spawned). PauseMenu uses this to bind UI.</summary>
    public static PlayerGyroMovement Active { get; private set; }

    // ─── Persistence ──────────────────────────────────────────────────────
    private const string SENSITIVITY_KEY = "gyro_sensitivity";

    [Header("Movement")]
    public float moveSpeed = 12f;
    public float deadZone  = 0.1f;
    public bool  invertX   = false;
    public bool  invertY   = false;

    [Header("Sensitivity")]
    [Tooltip("Multiplier applied to the calibrated tilt input. 1 = neutral; 2 = twice as twitchy; 0.5 = half. Persists across sessions.")]
    [Range(0.2f, 3f)] public float defaultSensitivity = 1f;

    [Header("Calibration")]
    [Tooltip("Seconds to wait after Start before sampling the sensor for auto-calibration. Sensors typically need ~0.3s to wake up on Android.")]
    public float autoCalibrationDelay = 0.5f;

    [Tooltip("Physical tilt angle (degrees) from the calibrated neutral pose that maps to full stick deflection. Smaller = twitchier; larger = needs more tilt for full speed. 30° is a comfortable default.")]
    [Range(10f, 60f)] public float maxTiltDegrees = 30f;

    [Header("Editor Input")]
    public bool  useKeyboardInEditor = true;
    public float keyboardStrength    = 1f;

    // ─── Runtime state ────────────────────────────────────────────────────
    private float   fixedZ;
    // Captured neutral pose, expressed as per-axis tilt angles (radians).
    // Storing angles instead of raw gravity components avoids the saturation
    // / reversal you get near gravity = ±1 when subtracting raw vectors.
    private Vector2 calibrationAngles = Vector2.zero;
    private bool    isCalibrated      = false;
    private float   sensitivity       = 1f;

    private Vector2 currentMoveInput        = Vector2.zero;
    private Vector2 lastNonZeroMoveDirection = Vector2.zero;

    public Vector2 CurrentMoveInput          => currentMoveInput;
    public Vector2 LastNonZeroMoveDirection  => lastNonZeroMoveDirection;
    public bool    IsCalibrated              => isCalibrated;

    /// <summary>Tilt sensitivity multiplier. Setting saves to PlayerPrefs.</summary>
    public float Sensitivity
    {
        get => sensitivity;
        set
        {
            sensitivity = Mathf.Clamp(value, 0.2f, 3f);
            PlayerPrefs.SetFloat(SENSITIVITY_KEY, sensitivity);
            PlayerPrefs.Save();
        }
    }

    private void Awake()
    {
        Active = this;
        sensitivity = PlayerPrefs.GetFloat(SENSITIVITY_KEY, defaultSensitivity);
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    private void Start()
    {
        fixedZ = transform.position.z;

        if (GravitySensor.current != null)
        {
            InputSystem.EnableDevice(GravitySensor.current);
            Debug.Log("[PlayerGyroMovement] Using GravitySensor.");
        }
        else if (Accelerometer.current != null)
        {
            InputSystem.EnableDevice(Accelerometer.current);
            Debug.Log("[PlayerGyroMovement] Using Accelerometer.");
        }
        else
        {
            Debug.LogWarning("[PlayerGyroMovement] No mobile sensor found. Falling back to keyboard (editor only).");
        }

        // Auto-calibrate after a short delay so the sensor has settled.
        StartCoroutine(AutoCalibrateAfterDelay());
    }

    private IEnumerator AutoCalibrateAfterDelay()
    {
        // Use unscaled time so this still fires if something pauses Time.timeScale early.
        float t = 0f;
        while (t < autoCalibrationDelay)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        Calibrate();
    }

    /// <summary>
    /// Capture the current device tilt as the neutral pose. Called automatically
    /// shortly after Start; can be called manually (e.g. from a UI button).
    /// </summary>
    public void Calibrate()
    {
        calibrationAngles = ReadTiltAngles();
        isCalibrated = true;
        Debug.Log($"[PlayerGyroMovement] Calibrated — neutral tilt = ({calibrationAngles.x * Mathf.Rad2Deg:F1}°, {calibrationAngles.y * Mathf.Rad2Deg:F1}°).");
    }

    /// <summary>
    /// Discard the calibration offset (revert to legacy "flat on table = neutral").
    /// </summary>
    public void ResetCalibration()
    {
        calibrationAngles = Vector2.zero;
        isCalibrated = false;
        Debug.Log("[PlayerGyroMovement] Calibration reset to flat-on-table.");
    }

    /// <summary>
    /// Reads the device gravity vector and returns per-axis tilt angles in
    /// radians: x = lateral (left/right), y = longitudinal (forward/back).
    /// Each component is monotonic across the full ±90° physical tilt range,
    /// so the input never saturates or reverses the way raw (gx, gy) does
    /// near the poles of the gravity sphere.
    /// </summary>
    private Vector2 ReadTiltAngles()
    {
        Vector3 g = Vector3.zero;
        if (GravitySensor.current != null)
            g = GravitySensor.current.gravity.ReadValue();
        else if (Accelerometer.current != null)
            g = Accelerometer.current.acceleration.ReadValue();

        if (g.sqrMagnitude < 0.0001f) return Vector2.zero;
        g.Normalize();

        // atan2(component, length-of-other-two) gives the angle of that axis
        // from the horizontal plane, in [-π/2, π/2]. Linear in tilt angle.
        float lateralRad      = Mathf.Atan2(g.x, Mathf.Sqrt(g.y * g.y + g.z * g.z));
        float longitudinalRad = Mathf.Atan2(g.y, Mathf.Sqrt(g.x * g.x + g.z * g.z));
        return new Vector2(lateralRad, longitudinalRad);
    }

    private void Update()
    {
        Vector2 input = Vector2.zero;
        bool keyboardUsed = false;

#if UNITY_EDITOR
        if (useKeyboardInEditor && Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)  { input.x -= keyboardStrength; keyboardUsed = true; }
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) { input.x += keyboardStrength; keyboardUsed = true; }
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)  { input.y -= keyboardStrength; keyboardUsed = true; }
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)    { input.y += keyboardStrength; keyboardUsed = true; }
        }
#endif

        // Sensor read — only if keyboard isn't actively driving.
        if (!keyboardUsed)
        {
            // Work in tilt-angle space (radians, per-axis): subtracting the
            // calibrated neutral angle gives a delta that's linear in physical
            // tilt and can't reverse direction the way raw gravity components
            // do once the device passes ~45-60° from horizontal.
            Vector2 angles = ReadTiltAngles() - calibrationAngles;

            // Map delta-angle to stick deflection: maxTiltDegrees from neutral
            // = full deflection (±1). Sensitivity then scales on top of that.
            float maxRad = Mathf.Max(0.01f, maxTiltDegrees * Mathf.Deg2Rad);
            input = (angles / maxRad) * sensitivity;
        }

        if (invertX) input.x *= -1f;
        if (invertY) input.y *= -1f;

        if (Mathf.Abs(input.x) < deadZone) input.x = 0f;
        if (Mathf.Abs(input.y) < deadZone) input.y = 0f;

        input = Vector2.ClampMagnitude(input, 1f);

        currentMoveInput = input;

        if (input.sqrMagnitude > 0.0001f)
            lastNonZeroMoveDirection = input.normalized;

        Vector3 newPos = transform.position + new Vector3(input.x, input.y, 0f) * moveSpeed * Time.deltaTime;
        newPos.z = fixedZ;
        transform.position = newPos;
    }
}
