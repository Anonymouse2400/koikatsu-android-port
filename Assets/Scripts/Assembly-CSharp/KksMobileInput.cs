using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Central input arbitration for the Android port.
///
/// The stock game was written around desktop mouse input.  On Android the
/// EventSystem, the 3D transform guides and the camera all receive the same
/// finger.  This class latches UI touches and guide drags so that one gesture
/// owns the pointer for its whole lifetime.  It deliberately does not use
/// adb, a device service or any runtime bridge.
/// </summary>
public static class KksMobileInput
{
    private static readonly HashSet<int> UiFingers = new HashSet<int>();
    private static bool mouseUiLatch;
    private static int guideDragCount;

    public static bool IsCameraBlocked
    {
        get
        {
            Tick();
            return guideDragCount > 0 || UiFingers.Count > 0 || mouseUiLatch || IsTextInputFocused();
        }
    }

    public static bool HasTouch
    {
        get { return Input.touchCount > 0; }
    }

    public static bool IsGuideDragging
    {
        get { return guideDragCount > 0; }
    }

    public static void Tick()
    {
        EventSystem events = EventSystem.current;
        bool hasTouch = Input.touchCount > 0;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                UiFingers.Remove(touch.fingerId);
                continue;
            }

            if (events != null && events.IsPointerOverGameObject(touch.fingerId))
            {
                // If a finger started on a world object and later crossed a UI
                // element, the camera must stop for the rest of that gesture.
                UiFingers.Add(touch.fingerId);
            }
        }

        if (!hasTouch)
        {
            UiFingers.Clear();
        }

        bool mouseDown = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);
        bool mouseHeld = Input.GetMouseButton(0) || Input.GetMouseButton(1);
        if (mouseDown && events != null && events.IsPointerOverGameObject())
        {
            mouseUiLatch = true;
        }
        if (!mouseHeld && !hasTouch)
        {
            mouseUiLatch = false;
        }
    }

    public static bool IsCameraTouchBlocked(int fingerId)
    {
        Tick();
        return UiFingers.Contains(fingerId);
    }

    public static bool IsTextInputFocused()
    {
        if (TouchScreenKeyboard.visible)
        {
            return true;
        }
        EventSystem events = EventSystem.current;
        if (events == null || events.currentSelectedGameObject == null)
        {
            return false;
        }
        GameObject selected = events.currentSelectedGameObject;
        UnityEngine.UI.InputField legacy = selected.GetComponent<UnityEngine.UI.InputField>();
        if (legacy != null && legacy.isFocused)
        {
            return true;
        }
        TMPro.TMP_InputField tmp = selected.GetComponent<TMPro.TMP_InputField>();
        return tmp != null && tmp.isFocused;
    }

    public static int GetUsableTouchCount()
    {
        Tick();
        int count = 0;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled
                && !UiFingers.Contains(touch.fingerId))
            {
                count++;
            }
        }
        return count;
    }

    public static Touch GetUsableTouch(int index)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled
                || UiFingers.Contains(touch.fingerId))
            {
                continue;
            }
            if (index-- == 0)
            {
                return touch;
            }
        }
        return default(Touch);
    }

    public static void BeginGuideDrag(BaseCameraControl_Ver2 camera)
    {
        guideDragCount++;
    }

    public static void EndGuideDrag(BaseCameraControl_Ver2 camera)
    {
        if (guideDragCount > 0)
        {
            guideDragCount--;
        }
    }

    public static void ResetTransient()
    {
        UiFingers.Clear();
        mouseUiLatch = false;
        guideDragCount = 0;
    }

    /// <summary>
    /// Keeps the camera lock scoped to the guide that owns the drag.  The
    /// previous NoCtrlCondition is restored only if nobody else replaced our
    /// token, so an input field or a scene lock is never silently cleared.
    /// </summary>
    public sealed class GuideCameraLock
    {
        private BaseCameraControl_Ver2 camera;
        private BaseCameraControl_Ver2.NoCtrlFunc previous;
        private BaseCameraControl_Ver2.NoCtrlFunc token;
        private bool held;

        public void Acquire(BaseCameraControl_Ver2 target)
        {
            if (held)
            {
                return;
            }

            camera = target;
            if (camera != null)
            {
                previous = camera.NoCtrlCondition;
                token = () => true;
                camera.NoCtrlCondition = token;
            }
            BeginGuideDrag(camera);
            held = true;
        }

        public void Release()
        {
            if (!held)
            {
                return;
            }

            if (camera != null && camera.NoCtrlCondition == token)
            {
                camera.NoCtrlCondition = previous;
            }
            EndGuideDrag(camera);
            camera = null;
            previous = null;
            token = null;
            held = false;
        }
    }
}

[DefaultExecutionOrder(1000)]
public sealed class KksMobileInputBehaviour : MonoBehaviour
{
    private static KksMobileInputBehaviour instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (instance != null)
        {
            return;
        }
        GameObject go = new GameObject("[KKS] Mobile Input Guard");
        UnityEngine.Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<KksMobileInputBehaviour>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            UnityEngine.Object.Destroy(gameObject);
            return;
        }
        instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Update()
    {
        KksMobileInput.Tick();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this)
        {
            instance = null;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            KksMobileInput.ResetTransient();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        KksMobileInput.ResetTransient();
    }
}
