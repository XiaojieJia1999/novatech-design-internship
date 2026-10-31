using System.Collections.Generic;
using System.Reflection;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Yarn.Unity;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EnterToAdvanceDialogue : MonoBehaviour
{
    private static EnterToAdvanceDialogue instance;
    private static readonly List<RaycastResult> UiRaycastResults = new List<RaycastResult>();

    [SerializeField]
    private float clickMovementTolerance = 12f;

    private DialogueRunner runner;
    private LineAdvancer lineAdvancer;
    private MethodInfo requestLineHurryUpInternal;
    private bool pointerPressEligible;
    private Vector2 pointerPressPosition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        var go = new GameObject(nameof(EnterToAdvanceDialogue));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<EnterToAdvanceDialogue>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        CacheReferences();
    }

    private void Update()
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked
            || DialogueHistoryManager.BlocksGameplayInput
            || AvatarSelectionBootstrap.IsSelectionOpen)
        {
            pointerPressEligible = false;
            return;
        }

        if (!WasAdvancePressedThisFrame())
        {
            UpdatePointerAdvance();
            return;
        }

        if (IsTextInputFocused())
        {
            return;
        }

        if (HasSelectedSubmitTarget())
        {
            return;
        }

        TryAdvanceDialogue();
    }

    public static void AdvanceCurrentDialogue()
    {
        EnsureInstance();

        if (instance != null)
        {
            instance.TryAdvanceDialogue();
        }
    }

    /// <summary>
    /// Advances past the current line without first completing its typewriter effect.
    /// Intended for explicit Next controls whose label promises line navigation.
    /// </summary>
    public static void AdvanceCurrentDialogueImmediately()
    {
        EnsureInstance();

        if (instance != null)
        {
            instance.TryAdvanceDialogueImmediately();
        }
    }

    private void CacheReferences()
    {
        runner = Object.FindFirstObjectByType<DialogueRunner>();
        lineAdvancer = Object.FindFirstObjectByType<LineAdvancer>();

        if (lineAdvancer != null)
        {
            requestLineHurryUpInternal = typeof(LineAdvancer).GetMethod(
                "RequestLineHurryUpInternal",
                BindingFlags.Instance | BindingFlags.NonPublic);
        }
        else
        {
            requestLineHurryUpInternal = null;
        }
    }

    private static bool HasSelectedSubmitTarget()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected == null)
        {
            return false;
        }

        return ExecuteEvents.CanHandleEvent<ISubmitHandler>(selected);
    }

    private static bool IsTextInputFocused()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected == null)
        {
            return false;
        }

        return selected.GetComponent<TMP_InputField>() != null
            || selected.GetComponent<InputField>() != null;
    }

    private void UpdatePointerAdvance()
    {
        if (!TryGetPointerEvent(out bool pressedThisFrame, out bool releasedThisFrame, out Vector2 position))
        {
            return;
        }

        if (pressedThisFrame)
        {
            pointerPressPosition = position;
            pointerPressEligible = !IsPointerOverInteractiveTarget(position);
        }

        if (!releasedThisFrame)
        {
            return;
        }

        bool isClick = Vector2.Distance(pointerPressPosition, position) <= clickMovementTolerance;
        bool releasedOnInteractiveTarget = IsPointerOverInteractiveTarget(position);
        bool shouldAdvance = pointerPressEligible && isClick && !releasedOnInteractiveTarget;
        pointerPressEligible = false;

        if (shouldAdvance)
        {
            TryAdvanceDialogue();
        }
    }

    private void TryAdvanceDialogue()
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || DialogueHistoryManager.BlocksGameplayInput)
        {
            pointerPressEligible = false;
            return;
        }

        if (runner == null || lineAdvancer == null)
        {
            CacheReferences();
        }

        if (runner == null || !runner.IsDialogueRunning)
        {
            return;
        }

        if (lineAdvancer != null && requestLineHurryUpInternal != null)
        {
            requestLineHurryUpInternal.Invoke(lineAdvancer, null);
            return;
        }

        runner.RequestNextLine();
    }

    private void TryAdvanceDialogueImmediately()
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || DialogueHistoryManager.BlocksGameplayInput)
        {
            pointerPressEligible = false;
            return;
        }

        if (runner == null || lineAdvancer == null)
        {
            CacheReferences();
        }

        if (runner == null || !runner.IsDialogueRunning)
        {
            return;
        }

        if (lineAdvancer != null)
        {
            lineAdvancer.RequestNextLine();
            return;
        }

        runner.RequestNextLine();
    }

    private static bool IsPointerOverInteractiveTarget(Vector2 screenPosition)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }

        UiRaycastResults.Clear();
        var pointerData = new PointerEventData(eventSystem)
        {
            position = screenPosition
        };
        eventSystem.RaycastAll(pointerData, UiRaycastResults);

        foreach (var result in UiRaycastResults)
        {
            if (IsInteractiveTarget(result.gameObject))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInteractiveTarget(GameObject target)
    {
        if (target == null)
        {
            return false;
        }

        return target.GetComponentInParent<Selectable>() != null
            || target.GetComponentInParent<ScrollRect>() != null
            || ExecuteEvents.GetEventHandler<IPointerClickHandler>(target) != null
            || ExecuteEvents.GetEventHandler<IBeginDragHandler>(target) != null
            || ExecuteEvents.GetEventHandler<IDragHandler>(target) != null
            || ExecuteEvents.GetEventHandler<IEndDragHandler>(target) != null;
    }

    private bool TryGetPointerEvent(out bool pressedThisFrame, out bool releasedThisFrame, out Vector2 position)
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null)
        {
            pressedThisFrame = mouse.leftButton.wasPressedThisFrame;
            releasedThisFrame = mouse.leftButton.wasReleasedThisFrame;
            position = mouse.position.ReadValue();
            if (pressedThisFrame || releasedThisFrame)
            {
                return true;
            }
        }

        var touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            foreach (var touch in touchscreen.touches)
            {
                pressedThisFrame = touch.press.wasPressedThisFrame;
                releasedThisFrame = touch.press.wasReleasedThisFrame;
                if (!pressedThisFrame && !releasedThisFrame)
                {
                    continue;
                }

                position = touch.position.ReadValue();
                return true;
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        pressedThisFrame = Input.GetMouseButtonDown(0);
        releasedThisFrame = Input.GetMouseButtonUp(0);
        position = Input.mousePosition;
        return pressedThisFrame || releasedThisFrame;
#endif

        pressedThisFrame = false;
        releasedThisFrame = false;
        position = Vector2.zero;
        return false;
    }

    private static bool WasAdvancePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return false;
        }

        return keyboard.enterKey.wasPressedThisFrame
            || keyboard.numpadEnterKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
        return false;
#endif
    }
}
