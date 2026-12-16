using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

public class DiagonalScrollViewTests
{
    DiagonalScrollView view;
    GameObject canvasRoot;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        view = DiagonalScrollDemo.Build(8);
        canvasRoot = view.GetComponentInParent<Canvas>().gameObject;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(canvasRoot);
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es) Object.Destroy(es.gameObject);
        yield return null;
    }

    RectTransform Card(int i) => (RectTransform)view.content.Find("Card " + i);
    Vector2 Dir => view.direction.normalized;

    [Test]
    public void ItemsAreLaidOutAlongTheDiagonal()
    {
        Assert.AreEqual(8, view.Count);
        Assert.That(Vector2.Distance(Card(0).anchoredPosition, Vector2.zero), Is.LessThan(0.01f));
        for (int i = 1; i < 4; i++)
        {
            Vector2 expected = Dir * view.spacing * i;
            Assert.That(Vector2.Distance(Card(i).anchoredPosition, expected), Is.LessThan(0.01f), "card " + i);
        }
        Assert.That(Card(0).localScale.x, Is.EqualTo(view.centerScale).Within(0.001f));
        Assert.That(Card(1).localScale.x, Is.EqualTo(view.sideScale).Within(0.001f));
        Assert.AreEqual(view.content.childCount - 1, Card(0).GetSiblingIndex(), "centered card drawn on top");
    }

    [UnityTest]
    public IEnumerator ScrollToCentersTheItem()
    {
        view.ScrollTo(3);
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.AreEqual(3, view.SelectedIndex);
        Assert.That(Card(3).anchoredPosition.magnitude, Is.LessThan(0.5f));
        Assert.That(Card(3).localScale.x, Is.EqualTo(view.centerScale).Within(0.01f));
        Assert.AreEqual(view.content.childCount - 1, Card(3).GetSiblingIndex());
        Assert.That(Vector2.Distance(Card(0).anchoredPosition, -Dir * view.spacing * 3), Is.LessThan(1f));
    }

    [UnityTest]
    public IEnumerator DragAlongDiagonalMovesAndSnaps()
    {
        var es = EventSystem.current;
        var data = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        float scale = view.GetComponentInParent<Canvas>().scaleFactor;

        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.beginDragHandler);
        // Drag "backwards" along the diagonal by 1.3 items, in small steps across frames.
        for (int i = 0; i < 13; i++)
        {
            data.delta = -Dir * (view.spacing * 0.1f) * scale;
            ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.dragHandler);
            yield return null;
        }
        // While dragging the list follows the pointer: card 0 is ~1.3 items back.
        Assert.That(Vector2.Dot(Card(0).anchoredPosition, Dir) / view.spacing, Is.EqualTo(-1.3f).Within(0.05f));

        // Let go slowly (no fling) so it snaps to the nearest item.
        yield return new WaitForSecondsRealtime(0.2f);
        data.delta = Vector2.zero;
        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.dragHandler);
        yield return null;
        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.endDragHandler);
        yield return new WaitForSecondsRealtime(1.5f);

        Assert.AreEqual(1, view.SelectedIndex);
        Assert.That(Card(1).anchoredPosition.magnitude, Is.LessThan(0.5f));
    }

    [UnityTest]
    public IEnumerator FlingKeepsMovingThenSnapsToWholeItem()
    {
        var es = EventSystem.current;
        var data = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        float scale = view.GetComponentInParent<Canvas>().scaleFactor;

        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.beginDragHandler);
        for (int i = 0; i < 3; i++)
        {
            data.delta = -Dir * (view.spacing * 0.3f) * scale;
            ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.dragHandler);
            yield return null;
        }
        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.endDragHandler);
        yield return new WaitForSecondsRealtime(3f);

        Assert.That(view.SelectedIndex, Is.GreaterThan(1), "inertia carried it past where the finger stopped");
        float along = -Vector2.Dot(Card(0).anchoredPosition, Dir) / view.spacing;
        Assert.That(Mathf.Abs(along - Mathf.Round(along)), Is.LessThan(0.01f), "rests exactly on an item");
    }

    [UnityTest]
    public IEnumerator StopsAtEndsWhenNotLooping()
    {
        view.ScrollTo(100);
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.AreEqual(view.Count - 1, view.SelectedIndex);
        view.ScrollTo(-5);
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.AreEqual(0, view.SelectedIndex);
    }

    [UnityTest]
    public IEnumerator LoopWrapsAround()
    {
        view.loop = true;
        view.Previous();
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.AreEqual(view.Count - 1, view.SelectedIndex);
        Assert.That(Card(view.Count - 1).anchoredPosition.magnitude, Is.LessThan(0.5f));
        // Card 0 is now one step down the diagonal, not 7 steps up.
        Assert.That(Vector2.Distance(Card(0).anchoredPosition, Dir * view.spacing), Is.LessThan(1f));
    }

    [UnityTest]
    public IEnumerator MouseWheelStepsOneItem()
    {
        var data = new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -1) };
        ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.scrollHandler);
        yield return new WaitForSecondsRealtime(1f);
        Assert.AreEqual(1, view.SelectedIndex);
    }

    [UnityTest]
    public IEnumerator FarItemsAreHidden()
    {
        view.visibleRange = 2;
        yield return null;
        Assert.AreEqual(0f, Card(5).GetComponent<CanvasGroup>().alpha);
        Assert.IsFalse(Card(5).GetComponent<CanvasGroup>().blocksRaycasts);
        Assert.AreEqual(1f, Card(0).GetComponent<CanvasGroup>().alpha);
    }

    [UnityTest]
    public IEnumerator ClickingACardCentersIt()
    {
        Card(2).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.AreEqual(2, view.SelectedIndex);
    }

    [UnityTest]
    public IEnumerator TrackpadBurstOfSmallScrollsMovesOneItem()
    {
        // 30 tiny deltas in quick succession, like one short trackpad flick.
        for (int i = 0; i < 30; i++)
        {
            var data = new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -0.2f) };
            ExecuteEvents.Execute(view.gameObject, data, ExecuteEvents.scrollHandler);
        }
        yield return new WaitForSecondsRealtime(1f);
        Assert.AreEqual(1, view.SelectedIndex);
    }
}
