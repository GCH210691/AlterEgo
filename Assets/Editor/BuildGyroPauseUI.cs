#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UIImage = UnityEngine.UI.Image;

/// <summary>
/// One-shot generator: creates the gyro-tuning UI inside PausePanel
/// (sensitivity slider + label, Recalibrate button, Reset Calibration button)
/// and wires them into the PauseMenuController on the same scene.
/// Idempotent — re-running reuses existing children by name.
/// </summary>
public static class BuildGyroPauseUI
{
    [MenuItem("AlterEgo/Build/Gyro Pause UI")]
    public static void Build()
    {
        const string scenePath = "Assets/Scenes/demoscene.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Find PausePanel (may be inactive)
        GameObject pausePanel = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var ts = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in ts)
            {
                if (t.name == "PausePanel") { pausePanel = t.gameObject; break; }
            }
            if (pausePanel != null) break;
        }
        if (pausePanel == null) { Debug.LogError("[BuildGyroPauseUI] PausePanel not found."); return; }

        var ctrl = Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
        if (ctrl == null) { Debug.LogError("[BuildGyroPauseUI] PauseMenuController not found."); return; }

        // Layout cursor: stack new controls below existing buttons
        float y      = -120f;
        float stepY  = -60f;
        float width  = 360f;
        float height = 40f;

        // 1) Sensitivity label
        var label = FindOrCreate(pausePanel.transform, "GyroSensitivityLabel");
        var labelTmp = label.GetComponent<TextMeshProUGUI>();
        if (labelTmp == null) labelTmp = label.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "Sensitivity: 1.0x";
        labelTmp.alignment = TextAlignmentOptions.Center;
        labelTmp.fontSize = 28;
        labelTmp.color = Color.white;
        SetRect(label, new Vector2(width, height), new Vector2(0, y));
        y += stepY;

        // 2) Sensitivity slider
        var sliderGO = FindOrCreate(pausePanel.transform, "GyroSensitivitySlider");
        var slider   = sliderGO.GetComponent<Slider>();
        if (slider == null) slider = sliderGO.AddComponent<Slider>();
        SetRect(sliderGO, new Vector2(width, height), new Vector2(0, y));
        BuildSliderVisuals(sliderGO, slider);
        slider.minValue = 0.2f; slider.maxValue = 3f; slider.value = 1f;
        y += stepY;

        // 3) Recalibrate button
        var recalGO  = MakeButton(pausePanel.transform, "RecalibrateButton", "Recalibrate Gyro",
                                  new Vector2(width, 50f), new Vector2(0, y));
        y += -65f;

        // 4) Reset Calibration button
        var resetGO  = MakeButton(pausePanel.transform, "ResetCalibrationButton", "Reset Calibration",
                                  new Vector2(width, 50f), new Vector2(0, y));

        // Wire into controller
        var so = new SerializedObject(ctrl);
        AssignRef(so, "gyroSensitivitySlider",   slider);
        AssignRef(so, "gyroSensitivityLabel",    labelTmp);
        AssignRef(so, "recalibrateButton",       recalGO.GetComponent<Button>());
        AssignRef(so, "resetCalibrationButton",  resetGO.GetComponent<Button>());
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BuildGyroPauseUI] Done — gyro UI generated and wired.");
    }

    // ─── helpers ────────────────────────────────────────────────────────
    private static GameObject FindOrCreate(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) return t.gameObject;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRect(GameObject go, Vector2 size, Vector2 anchoredPos)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
    }

    private static void BuildSliderVisuals(GameObject sliderGO, Slider slider)
    {
        // Background
        var bg = FindOrCreate(sliderGO.transform, "Background");
        var bgImg = bg.GetComponent<UIImage>(); if (bgImg == null) bgImg = bg.AddComponent<UIImage>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        var bgRT = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0, 0.25f); bgRT.anchorMax = new Vector2(1, 0.75f);
        bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;

        // Fill area + Fill
        var fillArea = FindOrCreate(sliderGO.transform, "Fill Area");
        var faRT = fillArea.GetComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0, 0.25f); faRT.anchorMax = new Vector2(1, 0.75f);
        faRT.offsetMin = new Vector2(5, 0); faRT.offsetMax = new Vector2(-15, 0);

        var fill = FindOrCreate(fillArea.transform, "Fill");
        var fillImg = fill.GetComponent<UIImage>(); if (fillImg == null) fillImg = fill.AddComponent<UIImage>();
        fillImg.color = new Color(0.3f, 0.7f, 1f, 1f);
        var fillRT = fill.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = Vector2.zero; fillRT.offsetMax = Vector2.zero;
        fillRT.sizeDelta = new Vector2(10, 0);

        // Handle area + Handle
        var handleArea = FindOrCreate(sliderGO.transform, "Handle Slide Area");
        var haRT = handleArea.GetComponent<RectTransform>();
        haRT.anchorMin = new Vector2(0, 0); haRT.anchorMax = new Vector2(1, 1);
        haRT.offsetMin = new Vector2(10, 0); haRT.offsetMax = new Vector2(-10, 0);

        var handle = FindOrCreate(handleArea.transform, "Handle");
        var handleImg = handle.GetComponent<UIImage>(); if (handleImg == null) handleImg = handle.AddComponent<UIImage>();
        handleImg.color = Color.white;
        var handleRT = handle.GetComponent<RectTransform>();
        handleRT.sizeDelta = new Vector2(20, 0);

        slider.fillRect       = fillRT;
        slider.handleRect     = handleRT;
        slider.targetGraphic  = handleImg;
        slider.direction      = Slider.Direction.LeftToRight;
    }

    private static GameObject MakeButton(Transform parent, string name, string label, Vector2 size, Vector2 pos)
    {
        var go = FindOrCreate(parent, name);
        var img = go.GetComponent<UIImage>(); if (img == null) img = go.AddComponent<UIImage>();
        img.color = new Color(0.2f, 0.2f, 0.25f, 1f);
        var btn = go.GetComponent<Button>(); if (btn == null) btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        SetRect(go, size, pos);

        var txtGO = FindOrCreate(go.transform, "Text");
        var tmp = txtGO.GetComponent<TextMeshProUGUI>(); if (tmp == null) tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 26;
        tmp.color = Color.white;
        var trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        return go;
    }

    private static void AssignRef(SerializedObject so, string fieldName, Object value)
    {
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogWarning($"[BuildGyroPauseUI] Field '{fieldName}' not found."); return; }
        prop.objectReferenceValue = value;
    }
}
#endif
