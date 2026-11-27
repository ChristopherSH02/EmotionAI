using System.Linq;
using Convai.Runtime.Adapters.Networking;
using Convai.Runtime.Components;
using EmotionAI.Conversation;
using EmotionAI.Core;
using EmotionAI.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace EmotionAI.EditorTools
{
    /// <summary>
    /// Builds the start screen and settings menu into the open scene (EmotionAI > Build Menus In Open Scene)
    /// and wires them to the emotion system and ConvAI objects. Refuses to run if MenuCanvas already exists,
    /// so it never overwrites hand-made changes.
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string SettingsAssetPath = "Assets/_Project/Data/AppSettings.asset";
        private const string MenuVisibleChannelPath = "Assets/_Project/Data/MenuVisibleChannel.asset";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string CanvasName = "MenuCanvas";

        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.75f);
        private static readonly Color WindowColor = new Color(0.12f, 0.12f, 0.16f, 0.97f);
        private static readonly Color TextColor = new Color(0.95f, 0.95f, 0.95f);
        private static readonly Color SubtleTextColor = new Color(0.75f, 0.75f, 0.8f);
        private static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.38f);

        [MenuItem("EmotionAI/Build Menus In Open Scene")]
        public static void BuildFromMenu() => Debug.Log(Build());

        public static string Build()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(c => c.name == CanvasName))
                return $"[MenuSceneBuilder] {CanvasName} already exists in {scene.name}; nothing changed.";

            var emotionSystem = GameObject.Find("EmotionSystem");
            var roomManager = Object.FindFirstObjectByType<ConvaiRoomManager>();
            var convaiManager = Object.FindFirstObjectByType<ConvaiManager>();
            var character = Object.FindFirstObjectByType<ConvaiCharacter>();
            if (emotionSystem == null || roomManager == null || convaiManager == null || character == null)
                return "[MenuSceneBuilder] Needs EmotionSystem, ConvaiRoomManager, ConvaiManager and ConvaiCharacter in the open scene; nothing changed.";

            AppSettingsSO settings = LoadOrCreateAsset<AppSettingsSO>(SettingsAssetPath);
            BoolEventChannelSO menuVisible = LoadOrCreateAsset<BoolEventChannelSO>(MenuVisibleChannelPath);
            EnsureEventSystem();
            InputReader input = CreateInputReader();

            // Conversation-side status sources and settings consumers.
            var convaiStatus = AddOrGet<ConvaiStatus>(roomManager.gameObject);
            SetRef(convaiStatus, "_roomManager", roomManager);
            SetRef(convaiStatus, "_character", character);
            var micSetting = AddOrGet<ConvaiMicrophoneSetting>(roomManager.gameObject);
            SetRef(micSetting, "_convaiManager", convaiManager);
            SetRef(micSetting, "_settings", settings);
            var pttBlock = AddOrGet<PushToTalkMenuBlock>(roomManager.gameObject);
            SetRef(pttBlock, "_roomManager", roomManager);
            SetRef(pttBlock, "_menuVisibleChannel", menuVisible);
            SetRef(emotionSystem.GetComponent<EmotionContextBridge>(), "_settings", settings);
            SetRef(emotionSystem.GetComponent<EmotionDebugPanel>(), "_settings", settings);
            SetRef(emotionSystem.GetComponent<EmotionDebugPanel>(), "_menuVisibleChannel", menuVisible);

            // Canvas.
            var canvasGo = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Build menus");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var scaleApplier = canvasGo.AddComponent<UiScaleApplier>();
            SetRef(scaleApplier, "_settings", settings);

            // Main menu.
            var menuPanel = CreateDimPanel("MainMenuPanel", canvasGo.transform);
            var menuWindow = CreateWindow("Window", menuPanel.transform, new Vector2(1100f, 860f));
            CreateText("Title", menuWindow, "Dinner with Dolfus Damp", 52, FontStyles.Bold, TextColor, 70f);
            CreateText("Subtitle", menuWindow, "System check", 30, FontStyles.Normal, SubtleTextColor, 44f);
            var list = CreateVertical("StatusList", menuWindow, 12f);
            StatusRowView rowTemplate = CreateStatusRow(list);
            var summary = CreateText("Summary", menuWindow, "Checking...", 26, FontStyles.Italic, SubtleTextColor, 70f);
            CreateText("Hint", menuWindow, "Hold T to talk to Dolfus. Press Escape to open this menu again.",
                22, FontStyles.Normal, SubtleTextColor, 36f);
            var menuButtons = CreateHorizontal("Buttons", menuWindow, 24f, 80f);
            var startButton = CreateButton("StartButton", menuButtons, "Start conversation");
            var settingsButton = CreateButton("SettingsButton", menuButtons, "Settings");

            // Settings.
            var settingsPanel = CreateDimPanel("SettingsPanel", canvasGo.transform);
            var settingsWindow = CreateWindow("Window", settingsPanel.transform, new Vector2(1000f, 760f));
            CreateText("Title", settingsWindow, "Settings", 52, FontStyles.Bold, TextColor, 70f);
            var sendToggle = CreateToggle("SendEmotionsToggle", settingsWindow,
                "Send face and voice notes to Dolfus (off = test mode, nothing sent)");
            var debugToggle = CreateToggle("DebugPanelToggle", settingsWindow, "Show emotion debug panel");
            CreateText("MicrophoneLabel", settingsWindow, "Microphone for ConvAI", 28, FontStyles.Normal, TextColor, 40f);
            var micDropdown = CreateDropdown("MicrophoneDropdown", settingsWindow);
            CreateText("MicrophoneNote", settingsWindow,
                "The SER server chooses its microphone in its own picker window.", 22, FontStyles.Italic, SubtleTextColor, 32f);
            var scaleRow = CreateHorizontal("TextSizeRow", settingsWindow, 16f, 64f);
            CreateText("TextSizeLabel", scaleRow, "Text size", 28, FontStyles.Normal, TextColor, 64f, 260f);
            var smaller = CreateButton("SmallerButton", scaleRow, "A-", 120f);
            var scaleValue = CreateText("TextSizeValue", scaleRow, "100 %", 28, FontStyles.Bold, TextColor, 64f, 140f);
            scaleValue.alignment = TextAlignmentOptions.Center;
            var larger = CreateButton("LargerButton", scaleRow, "A+", 120f);
            var backButton = CreateButton("BackButton", settingsWindow, "Back");

            var settingsView = settingsPanel.AddComponent<SettingsView>();
            SetRef(settingsView, "_settings", settings);
            SetRef(settingsView, "_sendEmotionsToggle", sendToggle);
            SetRef(settingsView, "_debugPanelToggle", debugToggle);
            SetRef(settingsView, "_microphoneDropdown", micDropdown);
            SetRef(settingsView, "_smallerButton", smaller);
            SetRef(settingsView, "_largerButton", larger);
            SetRef(settingsView, "_uiScaleValue", scaleValue);
            SetRef(settingsView, "_backButton", backButton);
            settingsPanel.SetActive(false);

            var mainMenu = canvasGo.AddComponent<MainMenuView>();
            SetRef(mainMenu, "_menuPanel", menuPanel);
            SetRef(mainMenu, "_settingsView", settingsView);
            SetRef(mainMenu, "_input", input);
            SetRef(mainMenu, "_menuVisibleChannel", menuVisible);
            SetRef(mainMenu, "_rowTemplate", rowTemplate);
            SetRef(mainMenu, "_summary", summary);
            SetRef(mainMenu, "_startButton", startButton);
            SetRef(mainMenu, "_settingsButton", settingsButton);
            var so = new SerializedObject(mainMenu);
            var sources = so.FindProperty("_statusSources");
            MonoBehaviour[] statusSources =
            {
                emotionSystem.GetComponent<FERReceiver>(),
                emotionSystem.GetComponent<SERReceiver>(),
                convaiStatus,
                micSetting
            };
            sources.arraySize = statusSources.Length;
            for (int i = 0; i < statusSources.Length; i++)
                sources.GetArrayElementAtIndex(i).objectReferenceValue = statusSources[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            return $"[MenuSceneBuilder] Built {CanvasName}, EventSystem, InputReader, ConvaiStatus and ConvaiMicrophoneSetting in {scene.name}; saved={saved}.";
        }

        // ---------- Setup helpers ----------

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data")) AssetDatabase.CreateFolder("Assets/_Project", "Data");
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Build menus");
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static InputReader CreateInputReader()
        {
            var existing = Object.FindFirstObjectByType<InputReader>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            var go = new GameObject("InputReader");
            Undo.RegisterCreatedObjectUndo(go, "Build menus");
            var reader = go.AddComponent<InputReader>();
            var cancel = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.actionMap.name == "UI" && r.action.name == "Cancel");
            if (cancel == null) Debug.LogWarning("[MenuSceneBuilder] UI/Cancel action not found; assign InputReader's Menu Action by hand.");
            SetRef(reader, "_menuAction", cancel);
            return reader;
        }

        private static T AddOrGet<T>(GameObject go) where T : Component
        {
            // Explicit check: Unity's "fake null" for missing components does not work with ??.
            var existing = go.GetComponent<T>();
            return existing != null ? existing : Undo.AddComponent<T>(go);
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- UI element helpers ----------

        private static TMP_DefaultControls.Resources Resources() => new TMP_DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
        };

        private static GameObject CreateDimPanel(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.color = DimColor;   // raycast target on: blocks clicks to the scene behind
            return go;
        }

        /// <summary>Centred window with a fixed width; its height follows the content (ContentSizeFitter).</summary>
        private static Transform CreateWindow(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            go.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            go.GetComponent<UnityEngine.UI.Image>().color = WindowColor;
            var layout = go.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 40, 40);
            layout.spacing = 16f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.transform;
        }

        private static Transform CreateVertical(string name, Transform parent, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.transform;
        }

        private static Transform CreateHorizontal(string name, Transform parent, float spacing, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            var layout = go.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return go.transform;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size,
            FontStyles style, Color color, float height, float width = -1f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            var element = go.GetComponent<UnityEngine.UI.LayoutElement>();
            element.preferredHeight = height;
            if (width > 0f) element.preferredWidth = width;
            return tmp;
        }

        private static StatusRowView CreateStatusRow(Transform parent)
        {
            var row = CreateHorizontal("StatusRowTemplate", parent, 20f, 76f);
            var layout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            var marker = CreateText("Marker", row, "[ WAIT ]", 26, FontStyles.Bold, TextColor, 76f, 190f);
            var texts = CreateVertical("Texts", row, 2f);
            texts.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            var label = CreateText("Label", texts, "System", 28, FontStyles.Bold, TextColor, 36f);
            var detail = CreateText("Detail", texts, "Detail", 21, FontStyles.Normal, SubtleTextColor, 36f);
            var view = row.gameObject.AddComponent<StatusRowView>();
            SetRef(view, "_marker", marker);
            SetRef(view, "_label", label);
            SetRef(view, "_detail", detail);
            return view;
        }

        private static UnityEngine.UI.Button CreateButton(string name, Transform parent, string label, float width = 380f)
        {
            var go = TMP_DefaultControls.CreateButton(Resources());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.GetComponent<UnityEngine.UI.Image>().color = ButtonColor;
            var text = go.GetComponentInChildren<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 30;
            text.color = TextColor;
            var element = go.AddComponent<UnityEngine.UI.LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 72f;
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.Toggle CreateToggle(string name, Transform parent, string label)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Toggle), typeof(UnityEngine.UI.LayoutElement));
            root.transform.SetParent(parent, false);
            root.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 56f;

            var box = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            box.transform.SetParent(root.transform, false);
            var boxRect = box.GetComponent<RectTransform>();
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0f, 0.5f);
            boxRect.sizeDelta = new Vector2(44f, 44f);
            var boxImage = box.GetComponent<UnityEngine.UI.Image>();
            boxImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            boxImage.type = UnityEngine.UI.Image.Type.Sliced;

            var check = new GameObject("Checkmark", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            check.transform.SetParent(box.transform, false);
            Stretch(check.GetComponent<RectTransform>());
            var checkImage = check.GetComponent<UnityEngine.UI.Image>();
            checkImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            checkImage.color = Color.black;
            checkImage.raycastTarget = false;

            var text = CreateText("Label", root.transform, label, 26, FontStyles.Normal, TextColor, 56f);
            var textRect = text.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(64f, 0f);
            textRect.offsetMax = Vector2.zero;

            var toggle = root.GetComponent<UnityEngine.UI.Toggle>();
            toggle.targetGraphic = boxImage;
            toggle.graphic = checkImage;
            toggle.isOn = true;
            return toggle;
        }

        private static TMP_Dropdown CreateDropdown(string name, Transform parent)
        {
            var go = TMP_DefaultControls.CreateDropdown(Resources());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 60f;
            var dropdown = go.GetComponent<TMP_Dropdown>();
            dropdown.captionText.fontSize = 26;
            dropdown.itemText.fontSize = 24;
            var template = dropdown.template;
            template.sizeDelta = new Vector2(template.sizeDelta.x, 320f);
            var item = dropdown.itemText.transform.parent as RectTransform;   // "Item"
            item.sizeDelta = new Vector2(item.sizeDelta.x, 48f);
            var content = item.parent as RectTransform;                       // "Content"
            content.sizeDelta = new Vector2(content.sizeDelta.x, 52f);
            return dropdown;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
