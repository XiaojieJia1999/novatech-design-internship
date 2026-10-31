using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameBasedLearning.Avatar
{
    public sealed class AvatarSelectionBootstrap : MonoBehaviour
    {
        private const string GameSceneName = "GameScene";
        private const string MainMenuSceneName = "MainMenu";
        private const string RuntimeObjectName = "AvatarSelectionRuntime";

        private static AvatarSelectionBootstrap runtime;
        private static string previousSceneName;
        private static bool forceSelectionOnNextGameScene;

        public static bool IsSelectionOpen => runtime != null && runtime.selectionCanvas != null;

        public static void RequestSelectionOnNextGameScene()
        {
            forceSelectionOnNextGameScene = true;
        }

        private AvatarOption selectedOption;
        private TMP_InputField nameInputField;
        private TMP_Text nameHintText;
        private TMP_Text nameErrorText;
        private Button confirmButton;
        private Transform cardContainer;
        private PlayerController2D playerController;
        private PlayerAvatarApplier playerAvatarApplier;
        private GameObject selectionCanvas;
        private bool playerControllerWasEnabled;
        private bool hasEditedName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            var activeScene = SceneManager.GetActiveScene();
            EnsureRuntime().StartCoroutine(runtime.ConfigureSceneAfterLoad(activeScene, previousSceneName));
            previousSceneName = activeScene.name;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var fromSceneName = previousSceneName;
            previousSceneName = scene.name;
            EnsureRuntime().StartCoroutine(runtime.ConfigureSceneAfterLoad(scene, fromSceneName));
        }

        private static AvatarSelectionBootstrap EnsureRuntime()
        {
            if (runtime != null)
            {
                return runtime;
            }

            var existing = GameObject.Find(RuntimeObjectName);
            if (existing != null && existing.TryGetComponent(out runtime))
            {
                DontDestroyOnLoad(existing);
                return runtime;
            }

            var runtimeObject = new GameObject(RuntimeObjectName);
            DontDestroyOnLoad(runtimeObject);
            runtime = runtimeObject.AddComponent<AvatarSelectionBootstrap>();
            return runtime;
        }

        private IEnumerator ConfigureSceneAfterLoad(Scene scene, string fromSceneName)
        {
            if (!scene.IsValid())
            {
                yield break;
            }

            yield return null;

            var applier = PlayerAvatarApplier.EnsureOnPlayer();
            if (applier != null && PlayerAvatarProfile.HasSelection)
            {
                applier.ApplySelectedAvatar();
            }

            bool shouldForceSelection = forceSelectionOnNextGameScene && scene.name == GameSceneName;
            var shouldShowSelection = scene.name == GameSceneName
                && !global::GameSaveService.IsLoadingSavedGame
                && (shouldForceSelection || fromSceneName == MainMenuSceneName || !PlayerAvatarProfile.HasSelection);

            if (shouldShowSelection && selectionCanvas == null)
            {
                forceSelectionOnNextGameScene = false;
                Build(applier);
            }
        }

        private void Build(PlayerAvatarApplier applier)
        {
            if (selectionCanvas != null)
            {
                Destroy(selectionCanvas);
            }

            playerAvatarApplier = applier != null ? applier : PlayerAvatarApplier.EnsureOnPlayer();
            if (playerAvatarApplier != null)
            {
                playerController = playerAvatarApplier.GetComponent<PlayerController2D>();
            }

            if (playerController != null)
            {
                playerControllerWasEnabled = playerController.enabled;
                playerController.enabled = false;
            }

            EnsureEventSystem();

            var canvasObject = new GameObject("AvatarSelectionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            selectionCanvas = canvasObject;

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 500;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = CreatePanel(canvasObject.transform, "Overlay", Stretch(), new Color(0.04f, 0.06f, 0.08f, 0.88f), 0f);
            var dialog = CreatePanel(root.transform, "Dialog", Center(new Vector2(1420f, 820f), Vector2.zero), new Color(0.12f, 0.15f, 0.18f, 0.96f), 18f);

            CreateText(dialog.transform, "Title", "Choose Your Intern Engineer", 46, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, 335f), new Vector2(1040f, 80f));
            CreateText(dialog.transform, "Subtitle", "This name and avatar will represent you in the game.", 25, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0f, 280f), new Vector2(980f, 48f), new Color(0.78f, 0.84f, 0.88f, 1f));
            CreateText(dialog.transform, "NameLabel", "Name", 22, FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(-270f, 222f), new Vector2(130f, 44f), new Color(0.88f, 0.93f, 0.96f, 1f));
            nameInputField = CreateInputField(dialog.transform, "NameInputField", new Vector2(90f, 222f), new Vector2(560f, 58f));
            nameHintText = CreateText(dialog.transform, "NameHint", "Editable name", 18, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(98f, 177f), new Vector2(560f, 32f), new Color(0.72f, 0.79f, 0.84f, 1f));
            nameErrorText = CreateText(dialog.transform, "NameValidation", string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(98f, 177f), new Vector2(560f, 32f), new Color(1f, 0.55f, 0.48f, 1f));
            hasEditedName = false;

            var cardsRoot = CreatePanel(dialog.transform, "Cards", Center(new Vector2(1240f, 390f), new Vector2(0f, -55f)), new Color(0f, 0f, 0f, 0f), 0f);
            cardContainer = cardsRoot.transform;
            var layout = cardsRoot.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(220f, 350f);
            layout.spacing = new Vector2(24f, 0f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.padding = new RectOffset(18, 18, 18, 18);

            foreach (var option in PlayerAvatarProfile.Options)
            {
                CreateAvatarCard(option);
            }

            confirmButton = CreateButton(dialog.transform, "ConfirmButton", "Confirm", new Vector2(0f, -335f), new Vector2(320f, 76f), new Color(0.02f, 0.45f, 0.66f, 1f));
            confirmButton.onClick.AddListener(ConfirmSelection);

            SelectOption(PlayerAvatarProfile.HasSelection
                ? PlayerAvatarProfile.GetSelectedOption()
                : PlayerAvatarProfile.Options[0]);
            RefreshNameValidation();
            StartCoroutine(FocusNameInputNextFrame());
        }

        private void CreateAvatarCard(AvatarOption option)
        {
            var card = CreatePanel(cardContainer, option.Id, Center(new Vector2(220f, 360f), Vector2.zero), new Color(0.18f, 0.21f, 0.24f, 1f), 10f);
            var button = card.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.colors = ButtonColors(new Color(0.23f, 0.27f, 0.31f, 1f), new Color(0.28f, 0.34f, 0.38f, 1f));
            button.onClick.AddListener(() => SelectOption(option));

            var imageObject = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(card.transform, false);
            var imageRect = imageObject.GetComponent<RectTransform>();
            imageRect.anchorMin = new Vector2(0.5f, 1f);
            imageRect.anchorMax = new Vector2(0.5f, 1f);
            imageRect.pivot = new Vector2(0.5f, 1f);
            imageRect.anchoredPosition = new Vector2(0f, -28f);
            imageRect.sizeDelta = new Vector2(165f, 230f);

            var image = imageObject.GetComponent<Image>();
            image.sprite = PlayerAvatarApplier.LoadSprite(option.PreviewSpriteName);
            image.preserveAspect = true;

            CreateText(card.transform, "Age", $"Age {option.Age}", 20, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, -115f), new Vector2(190f, 34f), new Color(0.9f, 0.95f, 0.98f, 1f));
            CreateText(card.transform, "Gender", option.Gender, 18, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0f, -148f), new Vector2(190f, 32f), new Color(0.72f, 0.79f, 0.84f, 1f));
        }

        private void SelectOption(AvatarOption option)
        {
            selectedOption = option;

            for (var i = 0; i < cardContainer.childCount; i++)
            {
                var child = cardContainer.GetChild(i);
                var image = child.GetComponent<Image>();
                if (image == null)
                {
                    continue;
                }

                image.color = child.name == option.Id
                    ? new Color(0.12f, 0.36f, 0.48f, 1f)
                    : new Color(0.18f, 0.21f, 0.24f, 1f);
            }

            if (playerAvatarApplier != null)
            {
                playerAvatarApplier.ApplyAvatar(option);
            }

            if (nameInputField != null && !hasEditedName)
            {
                SetNameInputText(option.DisplayName);
            }

            RefreshNameValidation();
        }

        private void ConfirmSelection()
        {
            if (selectedOption == null)
            {
                return;
            }

            string playerDisplayName = nameInputField == null ? selectedOption.DisplayName : nameInputField.text;
            if (!PlayerAvatarProfile.TryValidateDisplayName(playerDisplayName, selectedOption.DisplayName, out var sanitizedName, out _))
            {
                RefreshNameValidation();
                return;
            }

            SetNameInputText(sanitizedName);
            PlayerAvatarProfile.SaveSelection(selectedOption, sanitizedName);

            if (playerAvatarApplier != null)
            {
                playerAvatarApplier.ApplyAvatar(selectedOption);
            }

            if (playerController != null)
            {
                playerController.enabled = playerControllerWasEnabled;
            }

            if (selectionCanvas != null)
            {
                Destroy(selectionCanvas);
                selectionCanvas = null;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(eventSystem, SceneManager.GetActiveScene());
        }

        private static GameObject CreatePanel(Transform parent, string name, RectTransformSpec spec, Color color, float radius)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            ApplyRect(panel.GetComponent<RectTransform>(), spec);

            var image = panel.GetComponent<Image>();
            image.color = color;

            return panel;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, int fontSize, FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 size)
        {
            return CreateText(parent, name, text, fontSize, style, alignment, position, size, Color.white);
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, int fontSize, FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 size, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var tmp = textObject.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color)
        {
            var buttonObject = CreatePanel(parent, name, Center(size, position), color, 10f);
            var button = buttonObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.colors = ButtonColors(color, new Color(color.r + 0.08f, color.g + 0.08f, color.b + 0.08f, color.a));
            CreateText(buttonObject.transform, "Label", label, 28, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, size);
            return button;
        }

        private TMP_InputField CreateInputField(Transform parent, string objectName, Vector2 position, Vector2 size)
        {
            var inputObject = CreatePanel(parent, objectName, Center(size, position), new Color(0.91f, 0.95f, 0.97f, 1f), 8f);
            var inputImage = inputObject.GetComponent<Image>();
            var outline = inputObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.62f, 0.86f, 0.65f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            outline.enabled = true;

            var input = inputObject.AddComponent<TMP_InputField>();
            input.targetGraphic = inputImage;
            input.characterLimit = PlayerAvatarProfile.MaxDisplayNameLength;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.selectionColor = new Color(0.02f, 0.45f, 0.66f, 0.5f);

            var textAreaObject = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textAreaObject.transform.SetParent(inputObject.transform, false);
            var textAreaRect = textAreaObject.GetComponent<RectTransform>();
            textAreaRect.anchorMin = Vector2.zero;
            textAreaRect.anchorMax = Vector2.one;
            textAreaRect.pivot = new Vector2(0.5f, 0.5f);
            textAreaRect.offsetMin = new Vector2(18f, 6f);
            textAreaRect.offsetMax = new Vector2(-18f, -6f);

            var text = CreateStretchText(textAreaObject.transform, "Text", string.Empty, 28, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.08f, 0.12f, 0.16f, 1f));
            var placeholder = CreateStretchText(textAreaObject.transform, "Placeholder", "Enter your name", 28, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.45f, 0.52f, 0.58f, 0.72f));
            text.raycastTarget = false;
            placeholder.raycastTarget = false;

            input.textViewport = textAreaRect;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.onValueChanged.AddListener(_ =>
            {
                hasEditedName = true;
                RefreshNameValidation();
            });
            input.customCaretColor = true;
            input.caretColor = new Color(0.02f, 0.45f, 0.66f, 1f);
            input.caretWidth = 3;
            input.caretBlinkRate = 0.85f;
            input.onSelect.AddListener(_ =>
            {
                outline.effectColor = new Color(0f, 0.58f, 1f, 1f);
                outline.effectDistance = new Vector2(6f, -6f);
                if (inputImage != null)
                {
                    inputImage.color = Color.white;
                }
            });
            input.onDeselect.AddListener(_ =>
            {
                outline.effectColor = new Color(0.18f, 0.62f, 0.86f, 0.65f);
                outline.effectDistance = new Vector2(2.5f, -2.5f);
                if (inputImage != null)
                {
                    inputImage.color = new Color(0.91f, 0.95f, 0.97f, 1f);
                }
            });
            return input;
        }

        private static TMP_Text CreateStretchText(Transform parent, string name, string text, int fontSize, FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var tmp = textObject.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            return tmp;
        }

        private void SetNameInputText(string value)
        {
            if (nameInputField == null)
            {
                return;
            }

            nameInputField.SetTextWithoutNotify(value ?? string.Empty);
            RefreshNameValidation();
        }

        private IEnumerator FocusNameInputNextFrame()
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            FocusNameInput();
        }

        private void FocusNameInput()
        {
            if (nameInputField == null || selectionCanvas == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(nameInputField.gameObject);
            }

            nameInputField.ForceLabelUpdate();
            nameInputField.Select();
            nameInputField.ActivateInputField();
            nameInputField.MoveTextEnd(false);
        }

        private bool RefreshNameValidation()
        {
            if (nameInputField == null)
            {
                return true;
            }

            string fallbackName = selectedOption == null ? PlayerAvatarProfile.Options[0].DisplayName : selectedOption.DisplayName;
            bool isValid = PlayerAvatarProfile.TryValidateDisplayName(nameInputField.text, fallbackName, out _, out var errorMessage);

            if (nameErrorText != null)
            {
                nameErrorText.text = isValid ? string.Empty : errorMessage;
            }

            if (nameHintText != null)
            {
                nameHintText.gameObject.SetActive(isValid);
            }

            if (nameInputField.targetGraphic != null)
            {
                nameInputField.targetGraphic.color = isValid
                    ? new Color(0.91f, 0.95f, 0.97f, 1f)
                    : new Color(1f, 0.86f, 0.83f, 1f);
            }

            if (confirmButton != null)
            {
                confirmButton.interactable = isValid;
            }

            return isValid;
        }

        private static ColorBlock ButtonColors(Color normal, Color highlighted)
        {
            return new ColorBlock
            {
                normalColor = normal,
                highlightedColor = highlighted,
                pressedColor = new Color(normal.r * 0.82f, normal.g * 0.82f, normal.b * 0.82f, normal.a),
                selectedColor = highlighted,
                disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static RectTransformSpec Stretch()
        {
            return new RectTransformSpec(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        }

        private static RectTransformSpec Center(Vector2 size, Vector2 position)
        {
            return new RectTransformSpec(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size, Vector2.zero, new Vector2(0.5f, 0.5f));
        }

        private static void ApplyRect(RectTransform rect, RectTransformSpec spec)
        {
            rect.anchorMin = spec.AnchorMin;
            rect.anchorMax = spec.AnchorMax;
            rect.pivot = spec.Pivot;

            if (spec.AnchorMin == spec.AnchorMax)
            {
                rect.anchoredPosition = spec.AnchoredPosition;
                rect.sizeDelta = spec.SizeDelta;
            }
            else
            {
                rect.offsetMin = spec.OffsetMin;
                rect.offsetMax = spec.OffsetMax;
            }
        }

        private readonly struct RectTransformSpec
        {
            public RectTransformSpec(Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 offset, Vector2 pivot)
            {
                AnchorMin = anchorMin;
                AnchorMax = anchorMax;
                AnchoredPosition = anchoredPosition;
                SizeDelta = sizeDelta;
                OffsetMin = offset;
                OffsetMax = offset;
                Pivot = pivot;
            }

            public Vector2 AnchorMin { get; }
            public Vector2 AnchorMax { get; }
            public Vector2 AnchoredPosition { get; }
            public Vector2 SizeDelta { get; }
            public Vector2 OffsetMin { get; }
            public Vector2 OffsetMax { get; }
            public Vector2 Pivot { get; }
        }
    }
}
