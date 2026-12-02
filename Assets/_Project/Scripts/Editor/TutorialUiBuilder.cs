using System.Collections.Generic;
using SushiPanic.Game.Board;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Furniture;
using SushiPanic.Game.Tutorial;
using SushiPanic.Game.UI;
using TMPro;
using TutorialKit;
using UnityEngine;
using UnityEngine.UI;
using static SushiPanic.Editor.UiBuilder;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the Tutorial Kit's overlay over the whole canvas, above every panel, and Sushi Panic's tutorial on it
    /// (spec §8): Mochi the chef talks from a paper card, a paw points, and the rest of the screen dims and holds touches
    /// back. Tags the shop, the edit button and the station signs, which stay hidden until their chapter.
    /// </summary>
    internal static class TutorialUiBuilder
    {
        private const string ChefName = "Mochi";

        // Light enough to keep the restaurant readable: the dim says "not now", not "game over".
        private static readonly Color Shade = new Color(0.05f, 0.07f, 0.14f, 0.7f);
        private static readonly string[] ShadeNames = { "Below", "Above", "Left", "Right" };
        private static readonly Vector2 BoxSize = new Vector2(960f, 280f);
        private static readonly Vector2 PointerSize = new Vector2(150f, 150f);
        private const float PortraitSize = 170f;

        // Clear of the edit bar, which the last chapter keeps on screen under the dialogue.
        private const float DialogueBottomMargin = 480f;

        /// <summary>The overlay goes on the canvas root, not the safe area, so it dims and blocks the whole screen.</summary>
        public static TutorialOverlay BuildOverlay(RectTransform safeArea)
        {
            RectTransform root = Rect("Tutorial", safeArea.parent);
            Stretch(root);

            RectTransform blocker = Rect("Blocker", root);
            Stretch(blocker);
            var blockerGraphic = blocker.gameObject.AddComponent<TutorialBlocker>();

            RectTransform shadeArea = Rect("Shades", root);
            Stretch(shadeArea);
            var shades = new Object[ShadeNames.Length];
            for (int i = 0; i < shades.Length; i++)
            {
                RectTransform shade = Rect(ShadeNames[i], shadeArea);
                shade.anchorMin = Vector2.zero;
                shade.anchorMax = Vector2.zero;
                shade.pivot = Vector2.zero;
                Image image = shade.gameObject.AddComponent<Image>();
                image.color = Shade;
                image.raycastTarget = false;
                shade.gameObject.SetActive(false);
                shades[i] = shade;
            }

            RectTransform content = Rect("Content", root);
            Stretch(content);
            content.gameObject.AddComponent<SafeAreaFitter>();
            TutorialDialogueBox dialogue = BuildDialogue(content);

            RectTransform pointer = Rect("Pointer", content);
            Place(pointer, new Vector2(0.5f, 0.5f), Vector2.zero, PointerSize);
            Image paw = pointer.gameObject.AddComponent<Image>();
            paw.sprite = IconPainter.Pointer();
            paw.preserveAspect = true;
            paw.raycastTarget = false;
            var pointerView = pointer.gameObject.AddComponent<TutorialPointer>();
            pointer.gameObject.SetActive(false);

            var overlay = root.gameObject.AddComponent<TutorialOverlay>();
            SerializedFields.Set(overlay, "_blocker", blockerGraphic);
            SerializedFields.Set(overlay, "_shadeArea", shadeArea);
            SerializedFields.Set(overlay, "_shades", shades);
            SerializedFields.Set(overlay, "_pointer", pointerView);
            SerializedFields.Set(overlay, "_dialogue", dialogue);

            var director = root.gameObject.AddComponent<TutorialDirector>();
            SerializedFields.Set(director, "_overlay", overlay);
            return overlay;
        }

        /// <summary>The world it points at is built after the UI.</summary>
        public static SushiTutorial CreateTutorial(TutorialOverlay overlay, Camera camera, BoardGrid board, DiningView dining,
            Transform[] stations, StationPanelView stationPanel, ShopPanelView shopPanel, FurnitureUiBuilder.HudButtons hud,
            EditModeView editMode, GatePromptView gatePrompt, CoinFlightView coinFlight)
        {
            var revealables = new List<Object>
            {
                Revealable(hud.Shop.gameObject, TutorialFeatures.Shop),
                Revealable(hud.Edit.gameObject, TutorialFeatures.Edit),
            };

            foreach (Transform station in stations)
            {
                revealables.Add(Revealable(Sign(station).gameObject, TutorialFeatures.StationPanels));
            }

            SerializedFields.Set(overlay, "_revealables", revealables.ToArray());

            var tutorial = new GameObject("Tutorial").AddComponent<SushiTutorial>();
            SerializedFields.Set(tutorial, "_director", overlay.GetComponent<TutorialDirector>());
            SerializedFields.Set(tutorial, "_chef._name", ChefName);
            SerializedFields.Set(tutorial, "_chef._portrait", IconPainter.ChefPortrait());
            SerializedFields.Set(tutorial, "_camera", camera);
            SerializedFields.Set(tutorial, "_board", board);
            SerializedFields.Set(tutorial, "_dining", dining);
            SerializedFields.Set(tutorial, "_sushiCounter", stations[0]);
            SerializedFields.Set(tutorial, "_sushiCounterSign", Sign(stations[0]));
            SerializedFields.Set(tutorial, "_stationPanel", stationPanel);
            SerializedFields.Set(tutorial, "_upgradeButtons", BuyButtons(SerializedFields.GetAll(stationPanel, "_upgrades")));
            SerializedFields.Set(tutorial, "_stationPanelClose", SerializedFields.Get<Button>(stationPanel, "_close").transform);
            SerializedFields.Set(tutorial, "_shopPanel", shopPanel);
            SerializedFields.Set(tutorial, "_shopButton", hud.Shop.transform);
            SerializedFields.Set(tutorial, "_shopBuyButtons", BuyButtons(SerializedFields.GetAll(shopPanel, "_rows")));
            SerializedFields.Set(tutorial, "_editMode", editMode);
            SerializedFields.Set(tutorial, "_editButton", hud.Edit.transform);
            SerializedFields.Set(tutorial, "_gatePrompt", gatePrompt);
            SerializedFields.Set(tutorial, "_coinFlight", coinFlight);
            return tutorial;
        }

        // A paper card that sits at the top or the bottom; the chef's portrait and name stick out of its top left corner.
        private static TutorialDialogueBox BuildDialogue(RectTransform content)
        {
            RectTransform holder = Rect("Dialogue", content);
            Stretch(holder);

            RectTransform box = Card("Box", holder, Paper);
            Place(box, new Vector2(0.5f, 0f), new Vector2(0f, 560f), BoxSize);
            box.GetComponent<Image>().raycastTarget = false;

            TMP_Text text = Text("Text", box, 42f, Ink, FontStyles.Bold);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 30f;
            text.fontSizeMax = 42f;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(60f, 60f);
            text.rectTransform.offsetMax = new Vector2(-60f, -70f);

            RectTransform speaker = Rect("Speaker", box);
            Stretch(speaker);

            RectTransform frame = Card("Portrait Frame", speaker, Mustard);
            Image frameImage = frame.GetComponent<Image>();
            frameImage.pixelsPerUnitMultiplier = 0.1f;
            frameImage.raycastTarget = false;
            Place(frame, new Vector2(0f, 1f), new Vector2(100f, 20f), new Vector2(PortraitSize, PortraitSize));
            RectTransform portraitRect = Rect("Portrait", frame);
            Stretch(portraitRect);
            portraitRect.offsetMin = new Vector2(10f, 10f);
            portraitRect.offsetMax = new Vector2(-10f, -10f);
            Image portrait = portraitRect.gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            RectTransform pill = Card("Name", speaker, Vermilion);
            pill.GetComponent<Image>().raycastTarget = false;
            Place(pill, new Vector2(0f, 1f), new Vector2(320f, 0f), new Vector2(220f, 64f));
            TMP_Text speakerName = Text("Label", pill, 36f, Color.white, FontStyles.Bold);
            Stretch(speakerName.rectTransform);

            TMP_Text hint = Text("Continue Hint", box, 28f, new Color(Ink.r, Ink.g, Ink.b, 0.6f), FontStyles.Italic);
            hint.text = "Tap to continue";
            hint.alignment = TextAlignmentOptions.Right;
            Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-180f, 32f), new Vector2(300f, 40f));

            var dialogue = holder.gameObject.AddComponent<TutorialDialogueBox>();
            SerializedFields.Set(dialogue, "_box", box);
            SerializedFields.Set(dialogue, "_text", text);
            SerializedFields.Set(dialogue, "_speaker", speaker.gameObject);
            SerializedFields.Set(dialogue, "_portrait", portrait);
            SerializedFields.Set(dialogue, "_speakerName", speakerName);
            SerializedFields.Set(dialogue, "_continueHint", hint.gameObject);
            SerializedFields.Set(dialogue, "_bottomMargin", DialogueBottomMargin);
            hint.gameObject.SetActive(false);
            box.gameObject.SetActive(false);
            return dialogue;
        }

        private static TutorialRevealable Revealable(GameObject target, string feature)
        {
            var revealable = target.AddComponent<TutorialRevealable>();
            SerializedFields.Set(revealable, "_feature", feature);
            return revealable;
        }

        private static Transform Sign(Transform station) =>
            station.Find("Panel Sign") ?? throw new System.InvalidOperationException($"{station.name} has no Panel Sign.");

        // The rows' Buy buttons, in the rows' order, which is the order the tutorial service names them in.
        private static Object[] BuyButtons(Object[] rows)
        {
            var buttons = new Object[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                buttons[i] = SerializedFields.Get<Button>(rows[i], "_buy").transform;
            }

            return buttons;
        }
    }
}
