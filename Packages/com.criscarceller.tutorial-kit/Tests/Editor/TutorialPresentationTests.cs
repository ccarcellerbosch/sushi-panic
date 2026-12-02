using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TutorialKit.Tests
{
    /// <summary>The pieces of the uGUI stage that decide what the player can touch, and the saved progress.</summary>
    public sealed class TutorialPresentationTests
    {
        private GameObject _object;

        [TearDown]
        public void TearDown()
        {
            if (_object != null)
            {
                Object.DestroyImmediate(_object);
            }
        }

        [Test]
        public void TheBlocker_TakesTouchesOutsideTheHole_AndLetsThoseInsideThrough()
        {
            TutorialBlocker blocker = CreateBlocker();
            blocker.Configure(isBlocking: true, hasHole: true, new Rect(100f, 100f, 50f, 50f));

            Assert.That(blocker.IsRaycastLocationValid(new Vector2(120f, 120f), null), Is.False, "inside the hole");
            Assert.That(blocker.IsRaycastLocationValid(new Vector2(10f, 10f), null), Is.True, "outside the hole");
        }

        [Test]
        public void TheBlocker_TakesEveryTouch_OrNone()
        {
            TutorialBlocker blocker = CreateBlocker();

            blocker.Configure(isBlocking: true, hasHole: false, default);
            Assert.That(blocker.IsRaycastLocationValid(new Vector2(120f, 120f), null), Is.True);

            blocker.Configure(isBlocking: false, hasHole: false, default);
            Assert.That(blocker.IsRaycastLocationValid(new Vector2(120f, 120f), null), Is.False);
        }

        [Test]
        public void AHiddenUiTarget_CannotBePointedAt()
        {
            _object = new GameObject("Button", typeof(RectTransform));
            _object.SetActive(false);
            var target = new RectTransformTarget((RectTransform)_object.transform);

            Assert.That(target.TryGetScreenRect(out _), Is.False);
        }

        [Test]
        public void ALineShownOnAHiddenBox_WritesItselfOut()
        {
            TutorialDialogueBox dialogue = CreateDialogueBox(out TMP_Text text);

            dialogue.Show(new DialogueLine("Hello there!", null, DialoguePlacement.Bottom, waitsForTap: true), isAtTop: false);

            Assert.That(dialogue.IsShown, Is.True);
            Assert.That(dialogue.IsWriting, Is.True, "the line is measured, so it starts unwritten");
            Assert.That(text.maxVisibleCharacters, Is.Zero);
        }

        [Test]
        public void Progress_RoundTripsThroughItsSavedForm()
        {
            var progress = new TutorialProgress();
            progress.MarkChapterDone("cook");
            progress.Reveal("shop");

            var restored = new TutorialProgress(progress.ToData());

            Assert.That(restored.IsChapterDone("cook"), Is.True);
            Assert.That(restored.IsRevealed("shop"), Is.True);
            Assert.That(restored.IsChapterDone("shop"), Is.False);
        }

        // A box as a scene builder would leave it: built, wired and hidden until the first line.
        private TutorialDialogueBox CreateDialogueBox(out TMP_Text text)
        {
            _object = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var holder = new GameObject("Dialogue", typeof(RectTransform));
            holder.transform.SetParent(_object.transform, false);
            var box = new GameObject("Box", typeof(RectTransform));
            box.transform.SetParent(holder.transform, false);
            ((RectTransform)box.transform).sizeDelta = new Vector2(900f, 260f);
            text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(box.transform, false);
            text.rectTransform.sizeDelta = new Vector2(800f, 200f);
            var speaker = new GameObject("Speaker", typeof(RectTransform));
            speaker.transform.SetParent(box.transform, false);
            Image portrait = new GameObject("Portrait", typeof(RectTransform)).AddComponent<Image>();
            portrait.transform.SetParent(speaker.transform, false);
            TMP_Text speakerName = new GameObject("Name", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            speakerName.transform.SetParent(speaker.transform, false);
            var hint = new GameObject("Hint", typeof(RectTransform));
            hint.transform.SetParent(box.transform, false);

            var dialogue = holder.AddComponent<TutorialDialogueBox>();
            var serialized = new SerializedObject(dialogue);
            serialized.FindProperty("_box").objectReferenceValue = box.transform;
            serialized.FindProperty("_text").objectReferenceValue = text;
            serialized.FindProperty("_speaker").objectReferenceValue = speaker;
            serialized.FindProperty("_portrait").objectReferenceValue = portrait;
            serialized.FindProperty("_speakerName").objectReferenceValue = speakerName;
            serialized.FindProperty("_continueHint").objectReferenceValue = hint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            box.SetActive(false);
            return dialogue;
        }

        private TutorialBlocker CreateBlocker()
        {
            _object = new GameObject("Blocker", typeof(RectTransform));
            return _object.AddComponent<TutorialBlocker>();
        }
    }
}
