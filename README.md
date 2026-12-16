# Diagonal Scroll View for Unity (uGUI)

A drop-in uGUI component that lays cards out on a **diagonal line** and lets you drag, fling, scroll or tap through them. The centered card grows and comes to the front, and the cards around it shrink and fade.

<p align="center">
  <img src="Docs/diagonal-scroll.gif" alt="Cards sliding along a diagonal: drag, fling, and snap" width="320">
</p>

Recorded from the included demo scene: a slow drag, a fling with momentum, a jump to a card, and a return to the start.

## Features

- **Diagonal layout.** Any direction works: `(1,-1)` runs top-left to bottom-right, `(1,1)` runs bottom-left to top-right.
- **Drag along the diagonal.** The list follows your finger, and a flick keeps it moving with momentum.
- **Snaps to the nearest card** when it slows down.
- **Center emphasis.** The centered card is scaled up and drawn on top. The others shrink and fade with distance.
- **Mouse wheel and trackpad**, one card per step. Trackpad scrolling adds up, so a single swipe doesn't jump dozens of cards.
- **Click a card to center it** (for cards that have a `Button`).
- **Optional endless loop.**
- **Rubber-band edges** when looping is off.
- **No dependencies**: no DOTween and no extra packages beyond uGUI.
- **Covered by 10 play-mode tests.**

## Requirements

- Unity **6000.3 (Unity 6.3 LTS)** or newer. The script itself only uses standard uGUI APIs, so it should also work in older versions.
- uGUI (`com.unity.ugui`) and the **Input System** package (`com.unity.inputsystem`). The demo uses `InputSystemUIInputModule`. The scroll view itself works with either input backend.

## Quick start

1. Open this folder in Unity Hub: **Add → Add project from disk**.
2. Open `Assets/Scenes/DiagonalScrollDemo.unity` and press **Play**.
3. Drag the cards diagonally, use the mouse wheel or trackpad, or click a card.

To regenerate the demo scene, use **Tools → Diagonal Scroll → Build Demo Scene**.

## Using it in your own project

Copy `Assets/DiagonalScroll/Runtime/DiagonalScrollView.cs` into your project. Then:

1. Create a UI **Image** for the scroll area and set its alpha to 0. It still receives drag events while invisible. Add a **RectMask2D** if cards should be clipped at its edges.
2. Add the **DiagonalScrollView** component to it.
3. Put your cards under a child `Content` object and assign that object to **Content**. If you leave Content empty, the scroll view's own children are used as the cards.
   - Don't add a Layout Group. The component positions the cards itself.

```csharp
scroll.ScrollTo(3);            // animate to card 3
scroll.JumpTo(0);              // jump instantly
scroll.Next(); scroll.Previous();
scroll.SelectedChanged += i => Debug.Log($"Centered: {i}");
scroll.Rebuild();              // call after adding/removing cards at runtime
```

### Inspector settings

| Setting | What it does |
|---|---|
| `direction` | Direction the list runs in |
| `spacing` | Distance between cards along the diagonal |
| `loop` | Wrap around endlessly |
| `startIndex` | Card centered on start |
| `clickToCenter` | Clicking a card's `Button` scrolls it to the center |
| `centerScale` / `sideScale` | Size of the centered card compared with the others |
| `minAlpha` / `visibleRange` | How much side cards fade, and how many stay visible on each side |
| `decelerationRate` / `maxVelocity` | How far a fling travels |
| `snapSpeed` / `snapVelocityThreshold` | How quickly and when it settles on a card |
| `scrollWheelThreshold` / `scrollStepCooldown` | How much wheel or trackpad scrolling moves one card |
| `edgeResistance` | Rubber-band strength past the first and last card |
| `useUnscaledTime` | On: animates in real time. Off: follows `Time.timeScale` |

## Tests

Run them in **Window → General → Test Runner → PlayMode**, or from the command line:

```bash
Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults results.xml
```

The tests cover:
- the diagonal layout and center emphasis
- `ScrollTo`
- dragging and snapping
- fling momentum
- clamping at the ends
- loop wrap-around
- the mouse wheel
- trackpad bursts
- hiding far cards
- click-to-center

## Project layout

```
Assets/DiagonalScroll/
  Runtime/DiagonalScrollView.cs   ← the component (the only file you need)
  Runtime/DiagonalScrollDemo.cs   ← builds the sample card UI
  Runtime/DemoAutoCapture.cs      ← "-capture <dir>": saves screenshots from a build
  Runtime/DemoRecorder.cs         ← "-record <dir>": saves 30 fps frames (used for the GIF)
  Editor/DemoSceneBuilder.cs      ← menu item + batch build entry point
  Tests/DiagonalScrollViewTests.cs
Assets/Scenes/DiagonalScrollDemo.unity
Docs/                             ← GIF and screenshots
```

### Re-recording the GIF

```bash
Unity -batchmode -quit -projectPath . -executeMethod DemoSceneBuilder.BuildPlayer
Builds/DiagonalScrollDemo.app/Contents/MacOS/DiagonalScrollDemo -screen-fullscreen 0 -screen-width 540 -screen-height 960 -record /tmp/frames
ffmpeg -framerate 30 -i /tmp/frames/frame_%04d.png -vf "fps=25,scale=320:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96[p];[b][p]paletteuse=dither=bayer" -loop 0 Docs/diagonal-scroll.gif
```
