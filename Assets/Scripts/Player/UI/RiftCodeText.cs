using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Skybreak.Player.UI
{
    /// <summary>
    /// The rift-code effect: text arrives as glowing runes that settle, letter by letter, into words. The Text keeps its final
    /// string the whole time, so nothing reflows while it types; this only changes the mesh. Needs the Skybreak Rift font,
    /// which holds the rune alphabet at U+E000. Runs on unscaled time because most pages are shown while the game is stopped.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class RiftCodeText : BaseMeshEffect
    {
        public float delay, lettersPerSecond = 52;
        [Tooltip("How many letters behind the cursor are still runes.")] public float runeTail = 5;
        public bool playOnEnable = true, retypeOnChange = true, cursor = true;
        public Color spark = new Color(.35f, 1f, .97f);
        /// <summary>A new letter appeared. Used for the typing ticks.</summary>
        public static event Action Typed;

        const int Runes = 28; const char First = '\uE000', Block = '\uE0FF';
        static string alphabet;
        static readonly List<UIVertex> stream = new List<UIVertex>(2048), output = new List<UIVertex>(2048);
        Text label; string typed = ""; float startedAt; int heard, letters; bool playing;

        Text Label => label != null ? label : label = GetComponent<Text>();
        public bool Playing => playing;
        int GlyphSize => Mathf.Max(8, Mathf.RoundToInt(Label.fontSize * Label.pixelsPerUnit));

        protected override void OnEnable() { base.OnEnable(); if (playOnEnable) Play(); }

        public void Play()
        {
            typed = Label.text; letters = 0; foreach (char c in typed) if (!char.IsWhiteSpace(c)) letters++;
            startedAt = Time.unscaledTime; heard = 0; playing = letters > 0; Request(); Label.SetVerticesDirty();
        }

        /// <summary>Sets new text and types it from the start; does nothing if the text is already there.</summary>
        public void Say(string text) { if (Label.text == text) return; Label.text = text; Play(); }

        void Request()
        {
            if (Label.font == null || !Label.font.dynamic) return;
            if (alphabet == null) { var c = new char[Runes + 1]; for (int i = 0; i < Runes; i++) c[i] = (char)(First + i); c[Runes] = Block; alphabet = new string(c); }
            Label.font.RequestCharactersInTexture(alphabet, GlyphSize, Label.fontStyle);
        }

        float Head => (Time.unscaledTime - startedAt - delay) * lettersPerSecond;

        void Update()
        {
            if (retypeOnChange && Label.text != typed) Play();
            if (!playing) return;
            Request();
            float head = Head; int shown = Mathf.Clamp(Mathf.FloorToInt(head), 0, letters);
            if (shown > heard) { heard = shown; Typed?.Invoke(); }
            if (head > letters + runeTail + 4 + lettersPerSecond * .5f) playing = false;
            Label.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || !playing) return;
            stream.Clear(); output.Clear(); vh.GetUIVertexStream(stream);
            float head = Head, scale = 1f / Label.pixelsPerUnit, size = Label.fontSize; int glyph = GlyphSize, flicker = Mathf.FloorToInt(Time.unscaledTime * 18);
            var font = Label.font; Vector3 at = default; bool haveCursor = false; UIVertex sample = default;
            for (int q = 0; q * 6 + 5 < stream.Count; q++)
            {
                int k = q * 6; float age = head - q;
                if (age < 0) { if (!haveCursor) { haveCursor = true; at = new Vector3(stream[k].position.x, stream[k + 4].position.y); sample = stream[k]; } break; }
                Vector3 tl = stream[k].position, br = stream[k + 2].position; float height = tl.y - br.y;
                if (age < runeTail && height > size * .38f)
                {
                    int pick = Mathf.Abs((q * 7919 + flicker * 104729 + q * flicker * 31) % Runes);
                    if (font.GetCharacterInfo((char)(First + pick), out var rune, glyph, Label.fontStyle))
                    {
                        float fit = Mathf.Clamp(height / Mathf.Max(1, (rune.maxY - rune.minY) * scale), .5f, 1.1f);
                        Quad(rune, new Vector3((tl.x + br.x) * .5f, br.y), fit * scale, stream[k], Tint(spark, stream[k].color, .75f + .25f * ((q + flicker) % 3)));
                    }
                    continue;
                }
                float hot = Mathf.Clamp01(1 - (age - runeTail) / 5);
                for (int i = 0; i < 6; i++) { var v = stream[k + i]; v.color = Color32.Lerp(v.color, Tint(spark, v.color, 1), hot); output.Add(v); }
            }
            if (!haveCursor && stream.Count >= 6) { int last = stream.Count - 6; haveCursor = true; at = new Vector3(stream[last + 1].position.x + size * .12f, stream[last + 4].position.y); sample = stream[last]; }
            if (cursor && haveCursor && head > -lettersPerSecond * .25f && (head < letters || Mathf.Repeat(Time.unscaledTime * 3.2f, 1) < .55f) && font.GetCharacterInfo(Block, out var block, glyph, Label.fontStyle))
                Quad(block, new Vector3(at.x + (block.maxX - block.minX) * scale * .5f, at.y), scale * .82f, sample, Tint(spark, sample.color, .9f));
            vh.Clear(); vh.AddUIVertexTriangleStream(output);
        }

        static Color32 Tint(Color c, Color32 keep, float strength) => new Color(c.r, c.g, c.b, keep.a / 255f * Mathf.Clamp01(strength));

        static void Quad(CharacterInfo g, Vector3 foot, float scale, UIVertex like, Color32 color)
        {
            float w = (g.maxX - g.minX) * scale * .5f, h = (g.maxY - g.minY) * scale;
            UIVertex V(float x, float y, Vector2 uv) { var v = like; v.position = foot + new Vector3(x, y); v.uv0 = uv; v.color = color; return v; }
            var tl = V(-w, h, g.uvTopLeft); var tr = V(w, h, g.uvTopRight); var br = V(w, 0, g.uvBottomRight); var bl = V(-w, 0, g.uvBottomLeft);
            output.Add(tl); output.Add(tr); output.Add(br); output.Add(br); output.Add(bl); output.Add(tl);
        }
    }
}
