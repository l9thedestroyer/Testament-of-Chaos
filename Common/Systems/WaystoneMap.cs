using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;
using ScriptureMod.Common.Players;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// The travel map: every sky city drawn where it really is, joined by constellation lines. Awakened waystones
    /// glow, dormant ones are a grey "?". Hover a city for its details and a route from where you stand; click an
    /// awakened one to travel. Drawn entirely with rectangles, so it needs no textures.
    /// </summary>
    public class WaystoneMap : UIElement
    {
        private static readonly Color Gold = new(255, 214, 110);
        private static readonly Color Crystal = new(140, 210, 255);

        /// <summary>The city the player is standing in (where the menu was opened), or -1.</summary>
        public int Here = -1;

        private int hovered = -1;

        // layout, rebuilt when the size or the number of cities changes
        private Vector2[] pos = Array.Empty<Vector2>();
        private float[] half = Array.Empty<float>();
        private readonly List<(int a, int b)> links = new();
        private Rectangle laidOut;
        private int laidCount = -1;
        private float minX, minY, scaleX, scaleY, offX, offY;

        // background stars: x, y (0..1) and a twinkle phase
        private readonly float[] starX = new float[90], starY = new float[90], starPhase = new float[90];

        public WaystoneMap()
        {
            var rand = new Random(7321);
            for (int i = 0; i < starX.Length; i++)
            {
                starX[i] = (float)rand.NextDouble();
                starY[i] = (float)rand.NextDouble();
                starPhase[i] = (float)(rand.NextDouble() * MathHelper.TwoPi);
            }
        }

        // ------------------------------------------------------------------ layout

        private Vector2 ToMap(float tileX, float tileY) =>
            new Vector2(offX + (tileX - minX) * scaleX, offY + (tileY - minY) * scaleY);

        private void Layout(Rectangle area)
        {
            var cities = ScriptureWorldSystem.Cities;
            if (area == laidOut && cities.Count == laidCount) return;
            laidOut = area;
            laidCount = cities.Count;

            minX = float.MaxValue; minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (SkyCityInfo c in cities)
            {
                minX = Math.Min(minX, c.X - c.HalfW); maxX = Math.Max(maxX, c.X + c.HalfW);
                minY = Math.Min(minY, c.Y); maxY = Math.Max(maxY, c.Y);
            }

            const float padX = 46f, padTop = 56f, padBottom = 40f;
            float w = area.Width - padX * 2f, h = area.Height - padTop - padBottom;
            scaleX = w / Math.Max(1f, maxX - minX);
            // flat worlds would be a thin line, so height gets its own (capped) scale
            scaleY = maxY - minY < 1f ? 0f : Math.Min(h / (maxY - minY), scaleX * 3f);
            offX = area.X + padX;
            offY = area.Y + padTop + (h - (maxY - minY) * scaleY) / 2f;

            pos = new Vector2[cities.Count];
            half = new float[cities.Count];
            for (int i = 0; i < cities.Count; i++)
            {
                pos[i] = ToMap(cities[i].X, cities[i].Y);
                half[i] = Math.Clamp(cities[i].HalfW * scaleX, cities[i].Capital ? 18f : 9f, 42f);
            }

            // every city is joined to its two nearest neighbours
            links.Clear();
            for (int i = 0; i < cities.Count; i++)
            {
                int first = -1, second = -1;
                for (int j = 0; j < cities.Count; j++)
                {
                    if (j == i) continue;
                    float d = Vector2.DistanceSquared(pos[i], pos[j]);
                    if (first < 0 || d < Vector2.DistanceSquared(pos[i], pos[first])) { second = first; first = j; }
                    else if (second < 0 || d < Vector2.DistanceSquared(pos[i], pos[second])) second = j;
                }
                foreach (int j in new[] { first, second })
                    if (j >= 0 && !links.Contains((Math.Min(i, j), Math.Max(i, j))))
                        links.Add((Math.Min(i, j), Math.Max(i, j)));
            }
        }

        // ------------------------------------------------------------------ drawing helpers

        private static void Box(SpriteBatch sb, float x, float y, float w, float h, Color c) =>
            sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)x, (int)y, Math.Max(1, (int)w), Math.Max(1, (int)h)),
                new Rectangle(0, 0, 1, 1), c);

        private static void Line(SpriteBatch sb, Vector2 a, Vector2 b, Color c, float thickness = 1f)
        {
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 0.5f) return;
            sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), c, d.ToRotation(),
                Vector2.Zero, new Vector2(len, thickness), SpriteEffects.None, 0f);
        }

        private static void Dashed(SpriteBatch sb, Vector2 a, Vector2 b, Color c, float phase)
        {
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 1f) return;
            Vector2 dir = d / len;
            for (float t = -(phase % 11f); t < len; t += 11f)
            {
                float s = Math.Max(0f, t), e = Math.Min(len, t + 6f);
                if (e > s) Line(sb, a + dir * s, a + dir * e, c, 2f);
            }
        }

        private static void Diamond(SpriteBatch sb, Vector2 p, int r, Color c)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int w = r - Math.Abs(dy);
                Box(sb, p.X - w, p.Y + dy, w * 2 + 1, 1, c);
            }
        }

        private static void Outline(SpriteBatch sb, Rectangle r, Color c)
        {
            Box(sb, r.X, r.Y, r.Width, 1, c);
            Box(sb, r.X, r.Bottom - 1, r.Width, 1, c);
            Box(sb, r.X, r.Y, 1, r.Height, c);
            Box(sb, r.Right - 1, r.Y, 1, r.Height, c);
        }

        private static void Text(SpriteBatch sb, string text, Vector2 at, Color c, float scale, float ax = 0.5f, float ay = 0f) =>
            Utils.DrawBorderString(sb, text, at, c, scale, ax, ay);

        // ------------------------------------------------------------------ the sky

        private void DrawBackdrop(SpriteBatch sb, Rectangle area, float time)
        {
            // deep night at the top, dawn at the bottom
            const int band = 4;
            for (int y = 0; y < area.Height; y += band)
            {
                float f = y / (float)area.Height;
                Color c = Color.Lerp(new Color(10, 14, 40), new Color(58, 74, 140), f);
                Box(sb, area.X, area.Y + y, area.Width, band, c);
            }

            for (int i = 0; i < starX.Length; i++)
            {
                float tw = 0.5f + 0.5f * (float)Math.Sin(time * 1.6f + starPhase[i]);
                Box(sb, area.X + starX[i] * area.Width, area.Y + starY[i] * area.Height * 0.85f, 1 + (i % 7 == 0 ? 1 : 0), 1 + (i % 7 == 0 ? 1 : 0),
                    Color.White * (0.25f + 0.6f * tw));
            }

            // slow drifting cloud banks
            for (int k = 0; k < 4; k++)
            {
                float span = area.Width + 260f;
                float x = (time * (5f + k * 3f) + k * 190f) % span - 130f;
                float y = area.Y + area.Height * (0.28f + k * 0.17f);
                Color cloud = new Color(200, 215, 255) * 0.06f;
                Box(sb, area.X + x, y, 120, 5, cloud);
                Box(sb, area.X + x + 18, y - 4, 76, 5, cloud);
                Box(sb, area.X + x + 40, y + 5, 90, 4, cloud);
            }

            Outline(sb, area, Gold * 0.7f);
            Outline(sb, new Rectangle(area.X + 3, area.Y + 3, area.Width - 6, area.Height - 6), Gold * 0.18f);
        }

        // ------------------------------------------------------------------ one island

        private void DrawIsland(SpriteBatch sb, int i, bool lit, bool hover, float time)
        {
            SkyCityInfo c = ScriptureWorldSystem.Cities[i];
            Vector2 p = pos[i];
            float hw = half[i];
            bool capital = c.Capital;

            Color top = lit ? new Color(255, 238, 175) : new Color(135, 145, 180);
            Color body = lit ? new Color(214, 176, 94) : new Color(78, 88, 124);
            Color under = lit ? new Color(150, 120, 70) : new Color(52, 60, 92);
            Color tower = lit ? new Color(245, 232, 200) : new Color(110, 120, 156);
            float pulse = 0.5f + 0.5f * (float)Math.Sin(time * 2f + i);

            // halo for awakened (and hovered) cities
            if (lit || hover)
                for (int k = 1; k <= 3; k++)
                    Box(sb, p.X - hw - k * 4, p.Y - 14 - k * 3, hw * 2 + k * 8, 22 + k * 6,
                        (hover ? Color.White : Gold) * (0.05f * (4 - k) * (0.6f + 0.4f * pulse)));

            // towers
            var rand = new Random(i * 7919 + 13);
            int towers = capital ? 6 : 3;
            for (int t = 0; t < towers; t++)
            {
                float tx = p.X - hw * 0.8f + (hw * 1.6f) * (t + 0.5f) / towers;
                float th = capital ? 7 + rand.Next(0, 13) : 4 + rand.Next(0, 7);
                if (capital && t == towers / 2) th = 24;
                Box(sb, tx - 1.5f, p.Y - th, 3, th, tower);
                Box(sb, tx - 0.5f, p.Y - th - 2, 1, 2, lit ? Gold : tower);
            }

            // the island itself: flat top, tapering underside
            int rows = capital ? 7 : 5;
            for (int dy = 0; dy < rows; dy++)
            {
                float w = hw * (1f - dy / (float)(rows + 1));
                Color rowColor = dy == 0 ? top : dy < rows - 2 ? body : under;
                Box(sb, p.X - w, p.Y + dy * 2, w * 2, 2, rowColor);
            }

            // the waystone: a floating crystal when awakened, a "?" while dormant
            float bob = (float)Math.Sin(time * 2.4f + i) * 1.5f;
            float crystalY = p.Y - (capital ? 40 : 20) + bob;
            if (lit)
            {
                Diamond(sb, new Vector2(p.X, crystalY), 5, Crystal * 0.35f);
                Diamond(sb, new Vector2(p.X, crystalY), 3, Crystal);
                Diamond(sb, new Vector2(p.X, crystalY), 1, Color.White);
            }
            else
                Text(sb, "?", new Vector2(p.X, crystalY - 5), new Color(160, 170, 200) * 0.9f, 0.8f);

            // you are here: a pulsing ring around the island
            if (i == Here)
            {
                Rectangle ring = new Rectangle((int)(p.X - hw - 6 - pulse * 3), (int)(p.Y - 16 - pulse * 3),
                    (int)(hw * 2 + 12 + pulse * 6), (int)(rows * 2 + 22 + pulse * 6));
                Outline(sb, ring, Crystal * (0.4f + 0.5f * pulse));
            }

            if (lit || hover || capital)
                Text(sb, CityNames.Get(i), new Vector2(p.X, p.Y + rows * 2 + 5),
                    hover ? Color.White : lit ? Gold : new Color(170, 180, 210), capital ? 0.8f : 0.68f);
        }

        // ------------------------------------------------------------------ the whole map

        protected override void DrawSelf(SpriteBatch sb)
        {
            Rectangle area = GetDimensions().ToRectangle();
            var cities = ScriptureWorldSystem.Cities;
            float time = Main.GlobalTimeWrappedHourly;

            DrawBackdrop(sb, area, time);
            if (cities.Count == 0)
            {
                Text(sb, "No sky cities in this world.", area.Center.ToVector2(), Color.White, 0.9f, 0.5f, 0.5f);
                return;
            }

            Layout(area);
            var me = Main.LocalPlayer.GetModPlayer<WaystonePlayer>();

            // which city is under the cursor (while the UI is drawn, Main.MouseScreen is already in UI space,
            // so it must NOT be divided by the UI scale again)
            Vector2 mouse = Main.MouseScreen;
            hovered = -1;
            if (area.Contains((int)mouse.X, (int)mouse.Y))
            {
                float best = float.MaxValue;
                for (int i = 0; i < pos.Length; i++)
                {
                    float dx = Math.Abs(mouse.X - pos[i].X), dy = mouse.Y - pos[i].Y;
                    if (dx > half[i] + 8f || dy < -30f || dy > 16f) continue;
                    float d = dx + Math.Abs(dy);
                    if (d < best) { best = d; hovered = i; }
                }
            }

            // constellation lines
            foreach (var (a, b) in links)
            {
                bool both = me.IsUnlocked(a) && me.IsUnlocked(b);
                Line(sb, pos[a], pos[b], both ? Gold * 0.4f : Color.White * 0.09f, 1f);
            }

            // the route from where you stand to the hovered city
            if (hovered >= 0 && Here >= 0 && hovered != Here)
                Dashed(sb, pos[Here], pos[hovered], me.IsUnlocked(hovered) ? Crystal : new Color(160, 170, 200) * 0.6f, time * 30f);

            // islands, the hovered one last so it sits on top
            for (int i = 0; i < pos.Length; i++)
                if (i != hovered) DrawIsland(sb, i, me.IsUnlocked(i), false, time);
            if (hovered >= 0) DrawIsland(sb, hovered, me.IsUnlocked(hovered), true, time);

            DrawPlayer(sb, area, time);
            DrawLegend(sb, area);
            if (hovered >= 0) DrawTooltip(sb, area, mouse, hovered, me);
        }

        /// <summary>Where you really are, which may be between cities.</summary>
        private void DrawPlayer(SpriteBatch sb, Rectangle area, float time)
        {
            Vector2 p = ToMap(Main.LocalPlayer.Center.X / 16f, Main.LocalPlayer.Center.Y / 16f);
            p.X = MathHelper.Clamp(p.X, area.X + 10, area.Right - 10);
            p.Y = MathHelper.Clamp(p.Y, area.Y + 10, area.Bottom - 30);
            float pulse = 0.5f + 0.5f * (float)Math.Sin(time * 4f);
            Diamond(sb, p, 5 + (int)(pulse * 2), Crystal * 0.25f);
            Diamond(sb, p, 3, new Color(90, 170, 255));
            Diamond(sb, p, 1, Color.White);
            Text(sb, "you", p + new Vector2(0f, 7f), Crystal, 0.6f);
        }

        private static void DrawLegend(SpriteBatch sb, Rectangle area)
        {
            float y = area.Bottom - 18f, x = area.X + 14f;
            Diamond(sb, new Vector2(x + 3, y + 7), 3, Crystal);
            Text(sb, "Awakened", new Vector2(x + 12, y), Gold, 0.62f, 0f);
            Text(sb, "?", new Vector2(x + 86, y - 1), new Color(160, 170, 200), 0.7f, 0f);
            Text(sb, "Dormant", new Vector2(x + 96, y), new Color(170, 180, 210), 0.62f, 0f);
            Diamond(sb, new Vector2(x + 168, y + 7), 3, new Color(90, 170, 255));
            Text(sb, "You", new Vector2(x + 177, y), Crystal, 0.62f, 0f);
            Text(sb, "Click an awakened city to travel", new Vector2(area.Right - 12, y), Color.White * 0.75f, 0.62f, 1f);
        }

        private void DrawTooltip(SpriteBatch sb, Rectangle area, Vector2 mouse, int city, WaystonePlayer me)
        {
            SkyCityInfo c = ScriptureWorldSystem.Cities[city];
            bool lit = me.IsUnlocked(city);
            string blocked = lit ? WaystoneSystem.CannotGo(city) : null;

            int tilesAway = (int)Math.Abs(c.X - Main.LocalPlayer.Center.X / 16f);
            string[] lines =
            {
                lit ? CityNames.Get(city) : c.Capital ? "Zion" : "Unknown city",
                c.Capital ? "The Capital of Heaven" : $"{(c.HalfW >= 70 ? "Large" : c.HalfW >= 48 ? "Medium" : "Small")} sky island",
                $"{tilesAway} tiles away",
                city == Here ? "You are here"
                    : !lit ? "Dormant: speak to its Warden"
                    : blocked ?? "Click to travel"
            };
            Color[] colors =
            {
                lit ? Gold : Color.White, new Color(190, 200, 230), new Color(190, 200, 230),
                city == Here ? Crystal : !lit ? new Color(255, 170, 120) : blocked != null ? new Color(255, 120, 120) : new Color(150, 255, 170)
            };

            var font = FontAssets.MouseText.Value;
            const float scale = 0.85f;
            float w = 0f;
            foreach (string s in lines) w = Math.Max(w, font.MeasureString(s).X * scale);
            float h = lines.Length * 20f + 10f;
            w += 20f;

            float x = Math.Min(mouse.X + 18f, area.Right - w - 6f);
            float y = Math.Min(mouse.Y + 14f, area.Bottom - h - 6f);
            Box(sb, x, y, w, h, new Color(12, 16, 40) * 0.94f);
            Outline(sb, new Rectangle((int)x, (int)y, (int)w, (int)h), Gold * 0.85f);
            for (int i = 0; i < lines.Length; i++)
                Text(sb, lines[i], new Vector2(x + 10f, y + 6f + i * 20f), colors[i], scale, 0f);
        }

        // ------------------------------------------------------------------ clicking

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            int city = hovered;
            if (city < 0 || city == Here) return;

            if (!Main.LocalPlayer.GetModPlayer<WaystonePlayer>().IsUnlocked(city))
            {
                Main.NewText("That waystone is dormant. Speak to the Warden of its city to awaken it.", 255, 230, 140);
                return;
            }
            WaystoneSystem.TravelTo(city);
        }
    }
}
