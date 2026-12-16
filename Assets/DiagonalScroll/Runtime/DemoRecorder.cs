using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// When the player is started with "-record &lt;folder&gt;", plays a scripted demo
/// (a drag, a fling, button-style jumps, then back to the start) and saves every
/// frame as a PNG at a fixed 30 fps, then quits. Used to make the README GIF.
/// </summary>
public class DemoRecorder : MonoBehaviour
{
    const int Fps = 30;
    string folder;
    int frame;
    bool recording;

    IEnumerator Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-record") folder = args[i + 1];
        if (folder == null) yield break;

        Directory.CreateDirectory(folder);
        Time.captureFramerate = Fps; // game time advances exactly 1/30 s per frame
        var view = FindFirstObjectByType<DiagonalScrollView>();
        view.useUnscaledTime = false; // follow the fixed recording clock
        var canvas = view.GetComponentInParent<Canvas>();

        yield return new WaitForSeconds(0.5f);      // let layout settle
        recording = true;
        StartCoroutine(CaptureLoop());

        yield return Hold(0.6f);

        // 1. Finger drags slowly down the diagonal by ~2 cards, then lifts (snaps).
        yield return Drag(view, canvas, -2.2f, 1.1f, holdBeforeRelease: true);
        yield return Hold(1.0f);

        // 2. A quick fling: inertia carries it a few cards, then it snaps.
        yield return Drag(view, canvas, -1.2f, 0.2f, holdBeforeRelease: false);
        yield return Hold(1.6f);

        // 3. Tap-style jumps back toward the start.
        view.ScrollTo(3);
        yield return Hold(1.0f);
        view.ScrollTo(0);
        yield return Hold(1.4f);

        recording = false;
        yield return null;
        Application.Quit();
    }

    IEnumerator Hold(float seconds)
    {
        int frames = Mathf.RoundToInt(seconds * Fps);
        for (int i = 0; i < frames; i++) yield return null;
    }

    // Simulates a pointer dragging along the list's diagonal.
    // items < 0 moves the list forward (toward later cards).
    IEnumerator Drag(DiagonalScrollView view, Canvas canvas, float items, float seconds, bool holdBeforeRelease)
    {
        var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.beginDragHandler);

        int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
        Vector2 dir = view.direction.normalized;
        float total = items * view.spacing * canvas.scaleFactor;
        float done = 0f;
        for (int i = 1; i <= frames; i++)
        {
            float t = (float)i / frames;
            float eased = holdBeforeRelease ? Mathf.SmoothStep(0f, 1f, t) : t;
            float step = total * eased - done;
            done += step;
            data.delta = dir * step;
            ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.dragHandler);
            yield return null;
        }
        if (holdBeforeRelease)
        {
            data.delta = Vector2.zero;
            yield return Hold(0.25f);
        }
        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.endDragHandler);
    }

    IEnumerator CaptureLoop()
    {
        while (recording)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, $"frame_{frame++:0000}.png"), tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
