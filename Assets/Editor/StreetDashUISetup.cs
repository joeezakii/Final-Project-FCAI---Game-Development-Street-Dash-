using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Editor utility that builds the Street Dash UI hierarchy (Start Screen, HUD, Game Over)
/// using legacy UnityEngine.UI controls and wires all references into UIManager.
/// </summary>
public static class StreetDashUISetup
{
    private const string StartScreenPanelName = "StartScreenPanel";
    private const string HudPanelName = "HUDPanel";
    private const string GameOverPanelName = "GameOverPanel";

    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
    private static readonly Color OverlayColor = new Color(0.05f, 0.06f, 0.1f, 0.8f);
    private static readonly Color PrimaryButtonColor = new Color(0.18f, 0.45f, 0.82f, 1f);
    private static readonly Color LowButtonColor = new Color(0.20f, 0.62f, 0.36f, 1f);
    private static readonly Color MediumButtonColor = new Color(0.85f, 0.56f, 0.14f, 1f);
    private static readonly Color HardButtonColor = new Color(0.80f, 0.22f, 0.22f, 1f);

    [MenuItem("Tools/Street Dash/Build & Wire UI")]
    public static void BuildAndWireUI()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Build & Wire Street Dash UI");
        int undoGroup = Undo.GetCurrentGroup();

        Font uiFont = LoadBuiltinFont();
        Canvas canvas = EnsureCanvas();
        EnsureEventSystem();

        UIManager uiManager = canvas.GetComponent<UIManager>();
        if (uiManager == null)
        {
            uiManager = Undo.AddComponent<UIManager>(canvas.gameObject);
        }

        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogWarning("[StreetDashUISetup] No GameManager found in the active scene. Assign it manually or add one before playing.");
        }

        WeaponSystem weaponSystem = Object.FindFirstObjectByType<WeaponSystem>();
        if (weaponSystem == null)
        {
            Debug.LogWarning("[StreetDashUISetup] No WeaponSystem found in the active scene. Assign it manually or add one before playing.");
        }

        RemoveExistingChild(canvas.transform, StartScreenPanelName);
        RemoveExistingChild(canvas.transform, HudPanelName);
        RemoveExistingChild(canvas.transform, GameOverPanelName);

        // Start Screen Panel
        GameObject startScreenPanel = CreatePanel(StartScreenPanelName, canvas.transform, OverlayColor, true);
        startScreenPanel.SetActive(true);

        Text titleText = CreateText(
            "TitleText",
            startScreenPanel.transform,
            uiFont,
            "Street Dash",
            96,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 220f),
            new Vector2(1000f, 140f));

        Button lowButton = CreateButton(
            "LowButton",
            startScreenPanel.transform,
            uiFont,
            "Low",
            LowButtonColor,
            new Vector2(0f, 30f),
            new Vector2(360f, 80f));

        Button mediumButton = CreateButton(
            "MediumButton",
            startScreenPanel.transform,
            uiFont,
            "Medium",
            MediumButtonColor,
            new Vector2(0f, -75f),
            new Vector2(360f, 80f));

        Button hardButton = CreateButton(
            "HardButton",
            startScreenPanel.transform,
            uiFont,
            "Hard",
            HardButtonColor,
            new Vector2(0f, -180f),
            new Vector2(360f, 80f));

        // HUD Panel (transparent background, non-blocking)
        GameObject hudPanel = CreatePanel(HudPanelName, canvas.transform, Color.clear, false);
        hudPanel.SetActive(false);

        Text scoreText = CreateText(
            "ScoreText",
            hudPanel.transform,
            uiFont,
            "Score: 0",
            44,
            FontStyle.Bold,
            TextAnchor.UpperLeft,
            Color.white,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(40f, -32f),
            new Vector2(600f, 80f));

        Text weaponText = CreateText(
            "WeaponText",
            hudPanel.transform,
            uiFont,
            "Weapon: None",
            44,
            FontStyle.Bold,
            TextAnchor.UpperRight,
            Color.white,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-40f, -32f),
            new Vector2(700f, 80f));

        // Game Over Panel
        GameObject gameOverPanel = CreatePanel(GameOverPanelName, canvas.transform, OverlayColor, true);
        gameOverPanel.SetActive(false);

        CreateText(
            "GameOverTitleText",
            gameOverPanel.transform,
            uiFont,
            "Game Over",
            92,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 220f),
            new Vector2(900f, 130f));

        Text finalScoreText = CreateText(
            "FinalScoreText",
            gameOverPanel.transform,
            uiFont,
            "Final Score: 0",
            48,
            FontStyle.Normal,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 85f),
            new Vector2(800f, 80f));

        Text bestScoreText = CreateText(
            "BestScoreText",
            gameOverPanel.transform,
            uiFont,
            "Best Score: 0",
            44,
            FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.90f, 0.45f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 5f),
            new Vector2(800f, 75f));

        Button restartButton = CreateButton(
            "RestartButton",
            gameOverPanel.transform,
            uiFont,
            "Restart",
            PrimaryButtonColor,
            new Vector2(0f, -135f),
            new Vector2(360f, 86f));

        // Wire UIManager serialized fields
        SerializedObject serializedUI = new SerializedObject(uiManager);
        serializedUI.Update();

        serializedUI.FindProperty("gameManager").objectReferenceValue = gameManager;
        serializedUI.FindProperty("weaponSystem").objectReferenceValue = weaponSystem;

        serializedUI.FindProperty("startScreenPanel").objectReferenceValue = startScreenPanel;
        serializedUI.FindProperty("hudPanel").objectReferenceValue = hudPanel;
        serializedUI.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;

        serializedUI.FindProperty("legacyTitleText").objectReferenceValue = titleText;
        serializedUI.FindProperty("lowDifficultyButton").objectReferenceValue = lowButton;
        serializedUI.FindProperty("mediumDifficultyButton").objectReferenceValue = mediumButton;
        serializedUI.FindProperty("hardDifficultyButton").objectReferenceValue = hardButton;

        serializedUI.FindProperty("legacyScoreText").objectReferenceValue = scoreText;
        serializedUI.FindProperty("legacyWeaponText").objectReferenceValue = weaponText;

        serializedUI.FindProperty("legacyFinalScoreText").objectReferenceValue = finalScoreText;
        serializedUI.FindProperty("legacyBestScoreText").objectReferenceValue = bestScoreText;
        serializedUI.FindProperty("restartButton").objectReferenceValue = restartButton;

        serializedUI.ApplyModifiedProperties();

        EditorUtility.SetDirty(uiManager);
        EditorUtility.SetDirty(canvas.gameObject);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(undoGroup);

        Selection.activeGameObject = canvas.gameObject;
        Debug.Log("[StreetDashUISetup] Built and wired Street Dash UI (StartScreenPanel, HUDPanel, GameOverPanel) on Canvas. Press Ctrl+S to save the scene.");
    }

    private static Canvas EnsureCanvas()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Canvas");
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Canvas");

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                canvasObject.layer = uiLayer;
            }

            canvas = Undo.AddComponent<Canvas>(canvasObject);
        }

        Undo.RecordObject(canvas, "Configure Canvas");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        EditorUtility.SetDirty(canvas);

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
        }

        Undo.RecordObject(scaler, "Configure CanvasScaler");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EditorUtility.SetDirty(scaler);

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
        }

        return canvas;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Create EventSystem");
            eventSystem = Undo.AddComponent<EventSystem>(eventSystemObject);
        }

#if ENABLE_INPUT_SYSTEM
        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Undo.DestroyObjectImmediate(legacyModule);
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        }
#else
        if (eventSystem.GetComponent<StandaloneInputModule>() == null)
        {
            Undo.AddComponent<StandaloneInputModule>(eventSystem.gameObject);
        }
#endif

        EditorUtility.SetDirty(eventSystem.gameObject);
    }

    private static Font LoadBuiltinFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return font;
    }

    private static void RemoveExistingChild(Transform parent, string childName)
    {
        Transform existing = parent.Find(childName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }
    }

    private static GameObject CreatePanel(string name, Transform parent, Color backgroundColor, bool raycastTarget)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        Undo.RegisterCreatedObjectUndo(panel, $"Create {name}");
        SetUILayer(panel);
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.GetComponent<Image>();
        image.color = backgroundColor;
        image.raycastTarget = raycastTarget;

        return panel;
    }

    private static Text CreateText(
        string name,
        Transform parent,
        Font font,
        string content,
        int fontSize,
        FontStyle fontStyle,
        TextAnchor alignment,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        Undo.RegisterCreatedObjectUndo(textObject, $"Create {name}");
        SetUILayer(textObject);
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        return text;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        Font font,
        string label,
        Color backgroundColor,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        Undo.RegisterCreatedObjectUndo(buttonObject, $"Create {name}");
        SetUILayer(buttonObject);
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Image image = buttonObject.GetComponent<Image>();
        image.color = backgroundColor;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        Text labelText = CreateText(
            "Label",
            buttonObject.transform,
            font,
            label,
            38,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            Color.white,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        labelText.verticalOverflow = VerticalWrapMode.Truncate;

        return button;
    }

    private static void SetUILayer(GameObject go)
    {
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
        {
            go.layer = uiLayer;
        }
    }
}
