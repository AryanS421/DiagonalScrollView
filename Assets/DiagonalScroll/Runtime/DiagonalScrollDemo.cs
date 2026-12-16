using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds a sample canvas with a DiagonalScrollView full of coloured cards.
/// Used by the editor menu (Tools > Diagonal Scroll > Build Demo Scene) and by the tests.
/// </summary>
public static class DiagonalScrollDemo
{
    static readonly Color[] Palette =
    {
        new Color(0.95f, 0.36f, 0.36f), new Color(0.98f, 0.62f, 0.29f), new Color(0.98f, 0.82f, 0.33f),
        new Color(0.46f, 0.80f, 0.45f), new Color(0.30f, 0.73f, 0.82f), new Color(0.36f, 0.52f, 0.93f),
        new Color(0.62f, 0.44f, 0.90f), new Color(0.90f, 0.42f, 0.73f),
    };

    public static DiagonalScrollView Build(int cardCount = 10, bool withEventSystem = true)
    {
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        // Background
        var bg = NewUI("Background", canvasGo.transform);
        Stretch(bg);
        bg.gameObject.AddComponent<Image>().color = new Color(0.09f, 0.10f, 0.14f);

        // Scroll view (needs a raycast-target graphic to receive drags)
        var viewRt = NewUI("DiagonalScrollView", canvasGo.transform);
        Stretch(viewRt);
        var hit = viewRt.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        viewRt.gameObject.AddComponent<RectMask2D>();

        var content = NewUI("Content", viewRt);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.sizeDelta = Vector2.zero;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for (int i = 0; i < cardCount; i++)
        {
            var card = NewUI("Card " + i, content);
            card.sizeDelta = new Vector2(420, 260);
            var img = card.gameObject.AddComponent<Image>();
            img.color = Palette[i % Palette.Length];
            card.gameObject.AddComponent<Button>();

            var label = NewUI("Label", card);
            Stretch(label);
            var text = label.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = "Card " + (i + 1);
            text.fontSize = 64;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
        }

        var view = viewRt.gameObject.AddComponent<DiagonalScrollView>();
        view.content = content;
        view.direction = new Vector2(1f, -1.2f);
        view.spacing = 330f;
        view.Rebuild();

        // Clicking a card centres it (DiagonalScrollView.clickToCenter wires the Buttons on Start).

        if (withEventSystem && Object.FindFirstObjectByType<EventSystem>() == null)
        {
#if ENABLE_INPUT_SYSTEM
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }

        return view;
    }

    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
