using Skybreak.LocalCombatLab;
using UnityEngine;
using UnityEngine.UI;

namespace Skybreak.Player
{
    // The Sunlance on screen: the message when the seed falls and when it is taken, the mark over the seed and over his heart,
    // and the gauge of the dawn beam above the magazine.
    public sealed partial class MissionInterface
    {
        CanvasGroup lanceMessage, lanceGroup, lanceMark; Text lanceTitle, lanceLine, lanceName, lanceState; Image lanceFill; RectTransform lanceKey, markFrame; Image[] markTicks; Text markText; float messageUntil; Sunlance.Stage lanceStage; bool beamTold;

        void BuildLance()
        {
            var m = Group2("Sunlance message", hud.transform, out lanceMessage); Center(m, 0, -148, 900, 92);
            var shade = Image("Shade", m, new Color(.05f, .025f, 0, .72f)); shade.sprite = glowSprite; Center(shade.rectTransform, 0, 0, 860, 150);
            lanceTitle = Code(Label(m, "", 34, new Color(1, .93f, .78f), 0, 0, 900, 44, FontStyle.Bold), 0, 26, gold); lanceTitle.alignment = TextAnchor.MiddleCenter; Center(lanceTitle.rectTransform, 0, 18, 900, 44); Glow(lanceTitle, gold, .28f);
            lanceLine = Code(Label(m, "", 18, gold, 0, 0, 900, 28), .4f, 60, gold); lanceLine.alignment = TextAnchor.MiddleCenter; Center(lanceLine.rectTransform, 0, -18, 900, 28); Glow(lanceLine, Color.black, .7f);

            var g = Group2("Dawn beam", hud.transform, out lanceGroup); BottomRight(g, 20, 112, 380, 62);
            var frame = Art("Beam gauge", "bar_frame", g, Color.white, true); Place(frame.rectTransform, 30, 26, 276, 32); lanceFill = Gauge(frame.transform, gold); lanceFill.fillAmount = 0;
            lanceName = Label(g, "DAWN BEAM", 13, gold, 42, 4, 150, 18); Glow(lanceName, Color.black, .6f);
            lanceState = Label(g, "", 13, muted, 150, 4, 144, 18); lanceState.alignment = TextAnchor.UpperRight; Glow(lanceState, Color.black, .6f);
            lanceKey = new GameObject("Beam key", typeof(RectTransform)).GetComponent<RectTransform>(); lanceKey.SetParent(g, false); Place(lanceKey, 316, 24, 40, 34); Keycap(lanceKey, "E", 0, 0, 38, gold, 32);

            markFrame = Group2("Sunlance mark", hud.transform, out lanceMark); Center(markFrame, 0, 0, 4, 4); markTicks = new Image[4];
            for (int i = 0; i < 4; i++) { markTicks[i] = Art("Mark", "tick", markFrame, gold); markTicks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45 + i * 90); Edge(markTicks[i]); }
            markText = Label(markFrame, "", 13, gold, 0, 0, 120, 18); markText.alignment = TextAnchor.MiddleCenter; Center(markText.rectTransform, 0, -36, 120, 18); Glow(markText, Color.black, .7f);
            lanceMessage.alpha = lanceGroup.alpha = lanceMark.alpha = 0;
        }
        static RectTransform Group2(string name, Transform parent, out CanvasGroup group) { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); group = r.gameObject.AddComponent<CanvasGroup>(); return r; }
        void Tell(string title, string line, float seconds) { lanceTitle.text = lanceLine.text = ""; Say(lanceTitle, title); Say(lanceLine, line); messageUntil = Time.unscaledTime + seconds; }

        void TickLance(MissionFlowController mission, LocalCombatDriver driver, float now, float dt)
        {
            var lance = mission.Lance; if (lance == null) return;
            if (lance.Now != lanceStage)
            {
                lanceStage = lance.Now;
                if (lanceStage == Sunlance.Stage.Falling) Tell("A SEED FALLS FROM THE BLOOM", "It holds the sunlight he stole. Take it.", 5);
                else if (lanceStage == Sunlance.Stage.Growing) Tell("SUNLANCE AWAKENED", "Sunlight cuts crystal. Aim near his heart.", 4.5f);
                else if (lanceStage == Sunlance.Stage.Absent) { messageUntil = 0; beamTold = false; }
            }
            if (lance.Beaming) messageUntil = 0;
            if (lance.Ready && !beamTold) { beamTold = true; Tell("DAWN BEAM READY", "Press E while he is in front of you.", 3.5f); }
            lanceMessage.alpha = Mathf.MoveTowards(lanceMessage.alpha, now < messageUntil ? 1 : 0, dt * 3.5f);

            bool held = lance.Equipped; lanceGroup.alpha = Mathf.MoveTowards(lanceGroup.alpha, held ? 1 : 0, dt * 3);
            if (held)
            {
                float full = lance.Beaming ? 1 - Mathf.Clamp01(lance.BeamClock / (lance.beamWindup + lance.beamSeconds)) : lance.Charge, beat = .5f + .5f * Mathf.Sin(now * 8);
                lanceFill.fillAmount = Mathf.MoveTowards(lanceFill.fillAmount, full, dt * 2.5f); lanceFill.color = lance.Ready ? Color.Lerp(gold, white, beat * .8f) : gold;
                lanceState.text = lance.Beaming ? "" : lance.Ready ? "READY" : "FILLS WITH HITS"; lanceState.color = lance.Ready ? white : muted; lanceKey.gameObject.SetActive(lance.Ready); lanceKey.localScale = Vector3.one * (1 + .06f * beat);
                if (!driver.Magazine.IsReloading) { ammunition.color = driver.Magazine.Rounds <= 5 ? ember : gold; for (int i = 0; i < pips.Length; i++) { float a = pips[i].color.a; pips[i].color = new Color(gold.r, gold.g, gold.b, a); } }
                if (lance.Locked) for (int i = 0; i < 5; i++) reticle[i].color = new Color(1, .86f, .5f, reticle[i].color.a);
            }

            // The mark: where the seed lies, and later his heart while the lance has hold of it.
            bool toSeed = lance.SeedOut, toHeart = !toSeed && held && (lance.Locked || lance.BeamHolds && lance.Beaming); float show = 0;
            if ((toSeed || toHeart) && driver.cameraView != null)
            {
                Vector3 v = driver.cameraView.WorldToViewportPoint(toSeed ? lance.Seed : lance.Heart); var size = canvas.rect.size; Vector2 at = new Vector2((v.x - .5f) * size.x, (v.y - .5f) * size.y);
                if (v.z < 0) at = new Vector2(at.x > 0 ? -size.x : size.x, -Mathf.Abs(at.y)); Vector2 edge = size * .5f - new Vector2(90, 120); bool outside = v.z < 0 || Mathf.Abs(at.x) > edge.x || Mathf.Abs(at.y) > edge.y;
                markFrame.anchoredPosition = new Vector2(Mathf.Clamp(at.x, -edge.x, edge.x), Mathf.Clamp(at.y, -edge.y, edge.y)); show = toSeed || !driver.IsScoped ? 1 : 0;
                float r = toSeed ? 26 + 3 * Mathf.Sin(now * 4) : 17 + 2 * Mathf.Sin(now * 9); for (int i = 0; i < 4; i++) { var t = markTicks[i].rectTransform; t.sizeDelta = toSeed ? new Vector2(7, 15) : new Vector2(5, 10); t.anchoredPosition = (Vector2)(t.localRotation * new Vector3(0, r)); }
                markText.text = toSeed ? outside ? "SUNSEED" : Mathf.RoundToInt(Vector3.Distance(driver.transform.position, lance.Seed)) + " M" : "";
            }
            lanceMark.alpha = Mathf.MoveTowards(lanceMark.alpha, show, dt * 9);
        }
    }
}
