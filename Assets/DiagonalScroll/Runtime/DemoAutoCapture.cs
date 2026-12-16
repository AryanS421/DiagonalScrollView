using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// When the player is started with "-capture &lt;folder&gt;", scrolls through the demo,
/// saves screenshots into that folder, then quits. Does nothing otherwise.
/// </summary>
public class DemoAutoCapture : MonoBehaviour
{
    IEnumerator Start()
    {
        string folder = null;
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-capture") folder = args[i + 1];
        if (folder == null) yield break;

        Directory.CreateDirectory(folder);
        var view = FindFirstObjectByType<DiagonalScrollView>();
        string log = "";
        view.SelectedChanged += i => log += "selected " + i + "\n";

        yield return new WaitForSeconds(1f);
        yield return Shot(folder, "1_start.png");

        view.ScrollTo(3);
        yield return new WaitForSeconds(0.12f);
        yield return Shot(folder, "2_mid_animation.png");

        yield return new WaitForSeconds(1.2f);
        yield return Shot(folder, "3_card4_centered.png");

        view.ScrollTo(view.Count - 1);
        yield return new WaitForSeconds(1.5f);
        yield return Shot(folder, "4_last_card.png");

        File.WriteAllText(Path.Combine(folder, "log.txt"), log + "final selected " + view.SelectedIndex + "\n");
        Application.Quit();
    }

    static IEnumerator Shot(string folder, string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name));
        yield return null;
        yield return null;
    }
}
