using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles the in-game pause menu.
/// - Pause button (top-left) opens the panel and freezes time.
/// - Continue resumes.
/// - Restart reloads the gameplay scene.
/// - Main Menu loads the main menu scene.
/// - Gyro sensitivity slider + reset-calibration button: live-tune the
///   <see cref="PlayerGyroMovement"/> while paused.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("Pause Button")]
    [SerializeField] private Button pauseButton;

    [Header("Pause Panel")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button     continueButton;
    [SerializeField] private Button     restartButton;
    [SerializeField] private Button     mainMenuButton;

    [Header("Gyro Controls (optional)")]
    [Tooltip("Slider for tilt sensitivity. Range mapped 0.2..3.0.")]
    [SerializeField] private Slider     gyroSensitivitySlider;
    [Tooltip("Optional label that shows the current sensitivity value (e.g. \"Sensitivity: 1.0x\").")]
    [SerializeField] private TMP_Text   gyroSensitivityLabel;
    [Tooltip("Recalibrates the gyroscope to whatever pose the player is currently holding the phone in.")]
    [SerializeField] private Button     recalibrateButton;
    [Tooltip("Resets the calibration offset to zero (flat-on-table = neutral). Used if calibration drifted badly.")]
    [SerializeField] private Button     resetCalibrationButton;

    [Header("Scene Names")]
    [SerializeField] private string gameplaySceneName = "demoscene";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPaused = false;

    // ---------------------------------------------------------------
    private void Start()
    {
        // Hide panel at start
        if (pausePanel != null) pausePanel.SetActive(false);

        // Wire core buttons
        if (pauseButton    != null) pauseButton.onClick.AddListener(TogglePause);
        if (continueButton != null) continueButton.onClick.AddListener(Resume);
        if (restartButton  != null) restartButton.onClick.AddListener(Restart);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);

        // Wire gyro controls (all optional — silently skipped if not assigned).
        if (gyroSensitivitySlider != null)
        {
            gyroSensitivitySlider.minValue = 0.2f;
            gyroSensitivitySlider.maxValue = 3f;
            gyroSensitivitySlider.value    = PlayerGyroMovement.Active != null
                                                ? PlayerGyroMovement.Active.Sensitivity
                                                : 1f;
            UpdateSensitivityLabel(gyroSensitivitySlider.value);
            gyroSensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }

        if (recalibrateButton      != null) recalibrateButton.onClick.AddListener(OnRecalibrateClicked);
        if (resetCalibrationButton != null) resetCalibrationButton.onClick.AddListener(OnResetCalibrationClicked);
    }

    // ---------------------------------------------------------------
    public void TogglePause()
    {
        if (isPaused) Resume();
        else          Pause();
    }

    public void Pause()
    {
        isPaused         = true;
        Time.timeScale   = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);

        // Re-sync slider in case sensitivity changed elsewhere.
        if (gyroSensitivitySlider != null && PlayerGyroMovement.Active != null)
        {
            gyroSensitivitySlider.SetValueWithoutNotify(PlayerGyroMovement.Active.Sensitivity);
            UpdateSensitivityLabel(gyroSensitivitySlider.value);
        }
    }

    public void Resume()
    {
        isPaused         = false;
        Time.timeScale   = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ─── Gyro handlers ─────────────────────────────────────────────────
    private void OnSensitivityChanged(float value)
    {
        if (PlayerGyroMovement.Active != null)
            PlayerGyroMovement.Active.Sensitivity = value;
        UpdateSensitivityLabel(value);
    }

    private void OnRecalibrateClicked()
    {
        if (PlayerGyroMovement.Active != null)
            PlayerGyroMovement.Active.Calibrate();
    }

    private void OnResetCalibrationClicked()
    {
        if (PlayerGyroMovement.Active != null)
            PlayerGyroMovement.Active.ResetCalibration();
    }

    private void UpdateSensitivityLabel(float value)
    {
        if (gyroSensitivityLabel != null)
            gyroSensitivityLabel.text = $"Sensitivity: {value:F1}x";
    }

    // ---------------------------------------------------------------
    // Safety: always restore time scale when this object is destroyed
    // (e.g. if something else loads a scene while paused)
    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
