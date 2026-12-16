using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A uGUI scroll view whose items sit on a diagonal line.
/// Drag (or use the mouse wheel) to move them along the diagonal. The item nearest
/// the center is scaled up and drawn on top, and the list snaps to it when released.
///
/// Setup: put this on a RectTransform that has an Image (alpha 0 is fine) so it
/// receives drag events, plus a RectMask2D if items should be clipped.
/// Every child of "content" (or of this object if content is empty) becomes an item.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class DiagonalScrollView : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    [Header("Layout")]
    [Tooltip("Parent of the items. Leave empty to use this object's children.")]
    public RectTransform content;
    [Tooltip("Direction the list runs in. (1,-1) = top-left to bottom-right.")]
    public Vector2 direction = new Vector2(1f, -1f);
    [Tooltip("Distance between neighbouring items along the diagonal, in canvas units.")]
    public float spacing = 220f;
    [Tooltip("Wrap around endlessly instead of stopping at the first and last item.")]
    public bool loop = false;
    [Tooltip("Index centered on start.")]
    public int startIndex = 0;
    [Tooltip("Clicking an item that has a Button scrolls it to the center.")]
    public bool clickToCenter = true;

    [Header("Look")]
    public float centerScale = 1.15f;
    public float sideScale = 0.75f;
    [Range(0f, 1f)] public float minAlpha = 0.3f;
    [Tooltip("How many items on each side of the center stay visible.")]
    public float visibleRange = 3f;

    [Header("Motion")]
    public float dragSensitivity = 1f;
    [Tooltip("Inertia: fraction of velocity kept per second (same idea as ScrollRect).")]
    [Range(0.001f, 0.999f)] public float decelerationRate = 0.135f;
    [Tooltip("How fast it settles on the nearest item.")]
    public float snapSpeed = 12f;
    [Tooltip("Below this speed (items/sec) inertia stops and snapping begins.")]
    public float snapVelocityThreshold = 1.5f;
    [Tooltip("Fastest fling, in items per second.")]
    public float maxVelocity = 40f;
    [Tooltip("Scroll amount (wheel notches / trackpad distance) needed to move one item.")]
    public float scrollWheelThreshold = 1f;
    [Tooltip("Minimum seconds between scroll-wheel steps.")]
    public float scrollStepCooldown = 0.1f;
    [Tooltip("On: animate in real time (ignores Time.timeScale). Off: follow game time.")]
    public bool useUnscaledTime = true;
    [Tooltip("Rubber-band resistance past the ends (non-loop only).")]
    [Range(0f, 1f)] public float edgeResistance = 0.35f;

    /// <summary>Raised when the centered item changes.</summary>
    public event System.Action<int> SelectedChanged;

    public int SelectedIndex => selected;
    public int Count => items.Count;

    readonly List<RectTransform> items = new List<RectTransform>();
    readonly List<CanvasGroup> groups = new List<CanvasGroup>();
    readonly List<int> drawOrder = new List<int>();

    float position;          // scroll position in item units; 0 = item 0 centered
    float velocity;          // items per second
    float? snapTarget;
    bool dragging;
    float lastDragMoveTime;
    float scrollAccumulator, lastScrollTime, lastScrollStepTime = -1f;
    int selected = -1;
    Canvas canvas;

    float Now => useUnscaledTime ? Time.unscaledTime : Time.time;
    float DeltaTime => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    Vector2 Dir => direction.sqrMagnitude > 0.0001f ? direction.normalized : new Vector2(1f, -1f).normalized;
    RectTransform Container => content != null ? content : (RectTransform)transform;

    void Start()
    {
        canvas = GetComponentInParent<Canvas>();
        Rebuild();
        position = Mathf.Clamp(startIndex, 0, Mathf.Max(0, items.Count - 1));
        snapTarget = position;
        Layout();

        if (clickToCenter)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var button = items[i].GetComponent<UnityEngine.UI.Button>();
                var item = items[i];
                if (button != null) button.onClick.AddListener(() => ScrollTo(items.IndexOf(item)));
            }
        }
    }

    /// <summary>Call after adding or removing children at runtime.</summary>
    public void Rebuild()
    {
        items.Clear();
        groups.Clear();
        foreach (Transform child in Container)
        {
            var rt = child as RectTransform;
            if (rt == null || !rt.gameObject.activeSelf) continue;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            items.Add(rt);
            var cg = rt.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();
            groups.Add(cg);
        }
    }

    /// <summary>Animate to an item (e.g. hook this to each item's Button.onClick).</summary>
    public void ScrollTo(int index)
    {
        if (items.Count == 0) return;
        velocity = 0f;
        if (loop)
        {
            int n = items.Count;
            float delta = Mathf.Repeat(index - position + n * 0.5f, n) - n * 0.5f;
            snapTarget = Mathf.Round(position + delta);
        }
        else
        {
            snapTarget = Mathf.Clamp(index, 0, items.Count - 1);
        }
    }

    /// <summary>Jump to an item with no animation.</summary>
    public void JumpTo(int index)
    {
        ScrollTo(index);
        if (snapTarget.HasValue) position = snapTarget.Value;
        Layout();
    }

    public void Next() => ScrollTo(Mathf.RoundToInt(snapTarget ?? position) + 1);
    public void Previous() => ScrollTo(Mathf.RoundToInt(snapTarget ?? position) - 1);

    // ---------- Input ----------

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        dragging = true;
        velocity = 0f;
        snapTarget = null;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || items.Count == 0) return;

        float scale = canvas != null ? canvas.scaleFactor : 1f;
        // Movement of the pointer along the diagonal, converted to item units.
        float along = Vector2.Dot(e.delta / scale, Dir) * dragSensitivity;
        float deltaItems = -along / spacing;

        if (!loop && (position < 0f || position > items.Count - 1))
            deltaItems *= edgeResistance;

        position += deltaItems;

        if (e.delta.sqrMagnitude > 0f) lastDragMoveTime = Now;
        float dt = Mathf.Max(DeltaTime, 1f / 120f);
        velocity = Mathf.Clamp(Mathf.Lerp(velocity, deltaItems / dt, 0.5f), -maxVelocity, maxVelocity);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) return;
        dragging = false;
        // Finger held still before release: no fling.
        if (Now - lastDragMoveTime > 0.1f) velocity = 0f;
        if (Mathf.Abs(velocity) < snapVelocityThreshold) SnapToNearest();
    }

    public void OnScroll(PointerEventData e)
    {
        float step = e.scrollDelta.y;
        if (Mathf.Approximately(step, 0f)) step = -e.scrollDelta.x;
        if (Mathf.Approximately(step, 0f) || items.Count == 0) return;

        // Trackpads send many small deltas; add them up so one swipe isn't dozens of items.
        if (Now - lastScrollTime > 0.3f) scrollAccumulator = 0f;
        lastScrollTime = Now;
        scrollAccumulator += step;
        if (Mathf.Abs(scrollAccumulator) < scrollWheelThreshold) return;
        if (Now - lastScrollStepTime < scrollStepCooldown) return;

        int current = Mathf.RoundToInt(snapTarget ?? position);
        ScrollTo(current - (int)Mathf.Sign(scrollAccumulator));
        scrollAccumulator = 0f;
        lastScrollStepTime = Now;
    }

    // ---------- Motion ----------

    void Update()
    {
        if (items.Count == 0) return;
        float dt = DeltaTime;

        if (!dragging)
        {
            if (!snapTarget.HasValue)
            {
                // Inertia
                position += velocity * dt;
                velocity *= Mathf.Pow(decelerationRate, dt);

                bool outOfBounds = !loop && (position < 0f || position > items.Count - 1);
                if (outOfBounds || Mathf.Abs(velocity) < snapVelocityThreshold)
                    SnapToNearest();
            }
            else
            {
                // Ease toward the snap target (frame-rate independent).
                float t = 1f - Mathf.Exp(-snapSpeed * dt);
                position = Mathf.Lerp(position, snapTarget.Value, t);
                if (Mathf.Abs(position - snapTarget.Value) < 0.001f)
                    position = snapTarget.Value;
            }
        }

        Layout();
    }

    void SnapToNearest()
    {
        velocity = 0f;
        float target = Mathf.Round(position);
        if (!loop) target = Mathf.Clamp(target, 0, items.Count - 1);
        snapTarget = target;
    }

    // ---------- Layout ----------

    void Layout()
    {
        int n = items.Count;
        if (n == 0) return;
        Vector2 dir = Dir;

        drawOrder.Clear();
        for (int i = 0; i < n; i++)
        {
            float offset = Offset(i);
            float dist = Mathf.Abs(offset);

            var rt = items[i];
            rt.anchoredPosition = dir * (offset * spacing);
            rt.localScale = Vector3.one * Mathf.Lerp(centerScale, sideScale, Mathf.Clamp01(dist));

            var cg = groups[i];
            bool visible = dist <= visibleRange + 0.5f;
            cg.alpha = visible ? Mathf.Lerp(1f, minAlpha, Mathf.Clamp01(dist / Mathf.Max(visibleRange, 0.01f))) : 0f;
            cg.blocksRaycasts = visible;

            drawOrder.Add(i);
        }

        // Farthest first, so the centered item is drawn on top.
        drawOrder.Sort((a, b) => Mathf.Abs(Offset(b)).CompareTo(Mathf.Abs(Offset(a))));
        for (int k = 0; k < drawOrder.Count; k++)
            items[drawOrder[k]].SetSiblingIndex(k);

        int nearest = loop
            ? (int)Mathf.Repeat(Mathf.Round(position), n)
            : Mathf.Clamp(Mathf.RoundToInt(position), 0, n - 1);
        if (nearest != selected)
        {
            selected = nearest;
            SelectedChanged?.Invoke(selected);
        }
    }

    float Offset(int i)
    {
        float offset = i - position;
        if (loop)
        {
            int n = items.Count;
            offset = Mathf.Repeat(offset + n * 0.5f, n) - n * 0.5f;
        }
        return offset;
    }
}
