#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UIImage = UnityEngine.UI.Image;

/// <summary>
/// One-shot menu to build/upgrade the Result scene UI:
/// - Adds a ResultSceneController if missing.
/// - Creates an upper-right HUD with 3 star icons, "+coin earned", and total coin.
/// - Auto-wires fields by searching the scene for existing widgets by name.
/// Idempotent: re-running won't duplicate the upper-right HUD.
/// </summary>
public static class BuildResultSceneUI
{
    [MenuItem("AlterEgo/Build/Result Scene UI")]
    public static void Build()
    {
        const string scenePath = "Assets/Scenes/Result.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Find Canvas
        Canvas canvas = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            canvas = go.GetComponentInChildren<Canvas>();
            if (canvas != null) break;
        }
        if (canvas == null)
        {
            Debug.LogError("[BuildResultSceneUI] No Canvas in Result.unity. Aborting.");
            return;
        }

        // ── Controller GameObject ────────────────────────────────────────────
        var controllerGO = GameObject.Find("ResultController");
        if (controllerGO == null)
        {
            controllerGO = new GameObject("ResultController");
            SceneManager.MoveGameObjectToScene(controllerGO, scene);
        }
        var controller = controllerGO.GetComponent<ResultSceneController>();
        if (controller == null) controller = controllerGO.AddComponent<ResultSceneController>();

        // ── Upper-right HUD panel ────────────────────────────────────────────
        var panel = canvas.transform.Find("UpperRightHUD") as RectTransform;
        if (panel == null)
        {
            var panelGO = new GameObject("UpperRightHUD",
                typeof(RectTransform), typeof(UIImage));
            panelGO.transform.SetParent(canvas.transform, false);
            panel = panelGO.GetComponent<RectTransform>();
            panel.anchorMin = new Vector2(0.70f, 0.78f);
            panel.anchorMax = new Vector2(0.985f, 0.985f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var bg = panelGO.GetComponent<UIImage>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
        }

        // 3 stars across the top of the panel
        var starIcons = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            string starName = $"Star{i + 1}";
            var star = panel.Find(starName) as RectTransform;
            if (star == null)
            {
                var starGO = new GameObject(starName,
                    typeof(RectTransform), typeof(UIImage));
                starGO.transform.SetParent(panel, false);
                star = starGO.GetComponent<RectTransform>();
                float w = 1f / 3f;
                star.anchorMin = new Vector2(i * w + 0.05f, 0.55f);
                star.anchorMax = new Vector2((i + 1) * w - 0.05f, 0.95f);
                star.offsetMin = Vector2.zero;
                star.offsetMax = Vector2.zero;

                var img = starGO.GetComponent<UIImage>();
                img.color = new Color(1f, 0.85f, 0.2f, 1f); // amber star
            }
            starIcons[i] = star.gameObject;
        }

        // Coin earned text (large, "+123")
        var coinEarned = EnsureTMPChild(panel, "CoinEarnedText",
            new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.55f),
            "+0", 44, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.35f, 1f));

        // Coin total text (small, "Total: 12345")
        var coinTotal = EnsureTMPChild(panel, "CoinTotalText",
            new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.28f),
            "Total: 0", 22, TextAlignmentOptions.Center, Color.white);

        // ── Find existing widgets by name to auto-wire ──────────────────────
        var stageName   = FindTMPInScene(scene, "StageName");
        var stageTime   = FindTMPInScene(scene, "StageTime")   ?? FindTMPInScene(scene, "TimeText");
        var bossTime    = FindTMPInScene(scene, "BossTime")    ?? FindTMPInScene(scene, "BossTimeText");
        var damageTaken = FindTMPInScene(scene, "DamageTaken") ?? FindTMPInScene(scene, "DamageTakenText");

        Button retryBtn  = FindButtonInScene(scene, "RetryButton");
        Button continueBtn = FindButtonInScene(scene, "StageSelectButton")
                          ?? FindButtonInScene(scene, "ContinueButton");

        // ── Wire serialized fields via SerializedObject ─────────────────────
        var so = new SerializedObject(controller);
        SetArray(so, "starIcons", starIcons);
        SetRef(so, "stageNameText",   stageName);
        SetRef(so, "stageTimeText",   stageTime);
        SetRef(so, "bossTimeText",    bossTime);
        SetRef(so, "damageTakenText", damageTaken);
        SetRef(so, "coinEarnedText",  coinEarned);
        SetRef(so, "coinTotalText",   coinTotal);
        SetRef(so, "continueButton",  continueBtn);
        SetRef(so, "retryButton",     retryBtn);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BuildResultSceneUI] Done. HUD added to upper-right; controller wired. " +
                  $"Stage='{(stageName != null ? stageName.name : "null")}', " +
                  $"Retry='{(retryBtn != null ? retryBtn.name : "null")}', " +
                  $"Continue='{(continueBtn != null ? continueBtn.name : "null")}'.");
    }

    private static TMP_Text EnsureTMPChild(RectTransform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax,
        string defaultText, int fontSize, TextAlignmentOptions align, Color color)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<TMP_Text>();

        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color;
        return tmp;
    }

    private static TMP_Text FindTMPInScene(Scene scene, string goName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                if (t.gameObject.name == goName) return t;
        }
        return null;
    }

    private static Button FindButtonInScene(Scene scene, string goName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true))
                if (b.gameObject.name == goName) return b;
        }
        return null;
    }

    private static void SetRef(SerializedObject so, string field, Object value)
    {
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[BuildResultSceneUI] Field '{field}' not found."); return; }
        p.objectReferenceValue = value;
    }

    private static void SetArray(SerializedObject so, string field, Object[] values)
    {
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[BuildResultSceneUI] Array field '{field}' not found."); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
#endif
