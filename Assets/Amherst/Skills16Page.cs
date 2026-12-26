using System.Globalization;
using UnityEngine;

// Skills page and lower-centre level-up line on the 1280x720 virtual canvas.
// Matches the palette, fonts and card style of Dashboard.cs, Menus.cs and Shops15Menu.cs.
namespace Amherst
{
    public sealed partial class Skills16
    {
        static readonly Color Skills16Ink = new Color(.045f, .092f, .136f, .95f);
        static readonly Color Skills16Milk = new Color(1f, .956f, .838f);
        static readonly Color Skills16Gold = new Color(1f, .745f, .234f);
        static readonly Color Skills16Mint = new Color(.34f, .906f, .814f);
        static readonly Color Skills16Muted = new Color(.68f, .765f, .77f);
        static readonly Color Skills16Glass = new Color(.025f, .055f, .082f, .82f);
        static readonly Color Skills16Shade = new Color(.018f, .03f, .044f, .88f);
        static readonly Color Skills16Card = new Color(.075f, .125f, .165f, .92f);
        static readonly Color Skills16Track = new Color(.14f, .20f, .24f, .95f);
        static readonly Color Skills16Btn = new Color(.16f, .232f, .26f);
        static readonly Color Skills16Notch = new Color(.045f, .092f, .136f, .85f);

        Font skills16Normal, skills16Bold, skills16Script;
        GUIStyle skills16Label;
        float skills16Scale = 1f, skills16W = 1280f, skills16H = 720f;
        bool skills16UiDirty = true;

        // Cached strings rebuilt only when values change (zero allocation per frame).
        string skills16HeaderSub = "DAY 1   ·   OVERALL 0%";
        readonly string[] skills16RowTitle = new string[Skills16Count];
        readonly string[] skills16RowScore = new string[Skills16Count];
        readonly string[] skills16RowFx = new string[Skills16Count];
        readonly string[] skills16RowNote = new string[Skills16Count];
        readonly string[] skills16BestLines = new string[7];
        string skills16GoalTitle = "";
        string skills16GoalBody = "";
        string skills16GoalHint = "";
        float skills16GoalFill;

        void Skills16InitUi()
        {
            skills16Normal = Resources.Load<Font>("barlow600");
            skills16Bold = Resources.Load<Font>("barlow800");
            skills16Script = Resources.Load<Font>("yellowtail400");
            skills16Label = new GUIStyle { clipping = TextClipping.Clip, padding = new RectOffset(), wordWrap = false };
        }

        void Skills16DrawGui()
        {
            var e = Event.current;
            if (e == null) return;
            bool repaint = e.type == EventType.Repaint;
            if (!skills16Open && !repaint) return;
            if (Valley.Testing && e.isMouse) return;

            if (skills16Label == null)
                skills16Label = new GUIStyle { clipping = TextClipping.Clip, padding = new RectOffset(), wordWrap = false };

            skills16Scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (skills16Scale <= 0f) return;
            skills16W = Screen.width / skills16Scale;
            skills16H = Screen.height / skills16Scale;

            var keep = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(skills16Scale, skills16Scale, 1f));
            try
            {
                if (skills16Open) Skills16DrawPage(repaint);
                else if (repaint) Skills16DrawNotice();
            }
            finally
            {
                GUI.matrix = keep;
            }
        }

        // Lower-centre level-up line. Repaint only, never over subtitles.
        void Skills16DrawNotice()
        {
            if (skills16NoticeLeft <= 0f || string.IsNullOrEmpty(skills16NoticeText)) return;
            if (Skills16NoticeBlocked(skills16Game)) return;

            float fadeIn = Mathf.Clamp01((Skills16NoticeDuration - skills16NoticeLeft) / 0.25f);
            float fadeOut = Mathf.Clamp01(skills16NoticeLeft / 0.45f);
            float a = fadeIn * fadeOut;
            if (a <= 0.01f) return;

            float w = Mathf.Clamp(skills16NoticeText.Length * 8.6f + 44f, 260f, 520f);
            float h = 28f;
            float x = (skills16W - w) * 0.5f;
            float y = skills16H - 72f;

            var bg = Skills16Shade; bg.a *= a;
            var accent = Skills16Gold; accent.a = a;
            var ink = Skills16Milk; ink.a = a;

            Skills16Fill(x, y, w, h, bg);
            Skills16Fill(x, y, 3f, h, accent);
            Skills16Text(skills16NoticeText, x + 10f, y, w - 16f, h, 14, ink, skills16Bold, TextAnchor.MiddleCenter);
        }

        void Skills16DrawPage(bool repaint)
        {
            if (skills16UiDirty) Skills16RefreshPageText();

            float wide = 920f, tall = 624f;
            float left = (skills16W - wide) * 0.5f;
            float top = (skills16H - tall) * 0.5f;
            var closeRect = new Rect(left + wide - 168f, top + tall - 52f, 140f, 36f);

            if (repaint)
            {
                Skills16Fill(0f, 0f, skills16W, skills16H, Skills16Glass);
                Skills16Fill(left, top, wide, tall, Skills16Ink);
                Skills16Fill(left, top, wide, 3f, Skills16Gold);

                // Header
                Skills16Text("Skills", left + 30f, top + 6f, 260f, 66f, 48, Skills16Gold, skills16Script, TextAnchor.MiddleLeft);
                Skills16Text(skills16HeaderSub, left + 220f, top + 30f, 440f, 28f, 14, Skills16Mint, skills16Bold, TextAnchor.MiddleLeft);
                Skills16Text(Pad16.Text("0  /  ESC   CLOSE"), left + wide - 210f, top + 30f, 180f, 28f, 14, Skills16Muted, skills16Bold, TextAnchor.MiddleRight);
                Skills16Fill(left + 28f, top + 76f, wide - 56f, 1f, Skills16Muted);

                // Left column: eight skill bars
                float colX = left + 28f;
                float colW = 564f;
                float rowY = top + 90f;
                float rowStep = 59f;

                for (int i = 0; i < Skills16Count; i++)
                {
                    float y = rowY + i * rowStep;
                    float val = skills16Val[i];
                    float frac = Mathf.Clamp01(val * 0.01f);

                    Skills16Text(Skills16Names[i], colX, y, 160f, 22f, 16, Skills16Milk, skills16Bold, TextAnchor.MiddleLeft);
                    Skills16Text(skills16RowTitle[i], colX + 162f, y, 310f, 22f, 14, Skills16Gold, skills16Bold, TextAnchor.MiddleLeft);
                    Skills16Text(skills16RowScore[i], colX + colW - 84f, y, 84f, 22f, 15, val >= 100f ? Skills16Gold : Skills16Mint, skills16Bold, TextAnchor.MiddleRight);

                    float barY = y + 24f;
                    Skills16Fill(colX, barY, colW, 8f, Skills16Track);
                    if (frac > 0f) Skills16Fill(colX, barY, colW * frac, 8f, val >= 100f ? Skills16Gold : Skills16Mint);
                    for (int n = 1; n <= 4; n++)
                        Skills16Fill(colX + colW * (n * 0.2f), barY, 1.5f, 8f, Skills16Notch);

                    Skills16Text(skills16RowFx[i], colX, y + 34f, 380f, 18f, 12, Skills16Muted, skills16Normal, TextAnchor.MiddleLeft);
                    if (!string.IsNullOrEmpty(skills16RowNote[i]))
                        Skills16Text(skills16RowNote[i], colX + colW - 170f, y + 34f, 170f, 18f, 12, Skills16Gold, skills16Bold, TextAnchor.MiddleRight);
                }

                // Right column: today's best + next goal
                float rightX = left + 616f;
                float rightW = 276f;

                // Card 1: Best of the day
                float bestY = top + 90f;
                float bestH = 248f;
                Skills16Fill(rightX, bestY, rightW, bestH, Skills16Card);
                Skills16Fill(rightX, bestY, 3f, bestH, Skills16Mint);
                Skills16Text("BEST OF THE DAY", rightX + 14f, bestY + 10f, rightW - 24f, 22f, 13, Skills16Mint, skills16Bold, TextAnchor.MiddleLeft);
                for (int i = 0; i < skills16BestLines.Length; i++)
                    Skills16Text(skills16BestLines[i], rightX + 14f, bestY + 38f + i * 28f, rightW - 24f, 24f, 14, Skills16Milk, skills16Normal, TextAnchor.MiddleLeft);

                // Card 2: Next goal
                float goalY = bestY + bestH + 16f;
                float goalH = 202f;
                Skills16Fill(rightX, goalY, rightW, goalH, Skills16Card);
                Skills16Fill(rightX, goalY, 3f, goalH, Skills16Gold);
                Skills16Text("NEXT GOAL", rightX + 14f, goalY + 10f, rightW - 24f, 22f, 13, Skills16Gold, skills16Bold, TextAnchor.MiddleLeft);
                Skills16Text(skills16GoalTitle, rightX + 14f, goalY + 36f, rightW - 24f, 44f, 16, Skills16Milk, skills16Bold, TextAnchor.UpperLeft, true);
                Skills16Fill(rightX + 14f, goalY + 86f, rightW - 28f, 7f, Skills16Track);
                if (skills16GoalFill > 0f)
                    Skills16Fill(rightX + 14f, goalY + 86f, (rightW - 28f) * Mathf.Clamp01(skills16GoalFill), 7f, Skills16Gold);
                Skills16Text(skills16GoalBody, rightX + 14f, goalY + 100f, rightW - 24f, 44f, 13, Skills16Mint, skills16Bold, TextAnchor.UpperLeft, true);
                Skills16Text(Pad16.Text(skills16GoalHint), rightX + 14f, goalY + 144f, rightW - 24f, 48f, 13, Skills16Muted, skills16Normal, TextAnchor.UpperLeft, true);

                // Footer
                Skills16Fill(left + 28f, top + tall - 62f, wide - 56f, 1f, Skills16Muted);
                Skills16Text("Titles every 20 pts   ·   Stamina & strength fade after 3 idle days",
                    left + 28f, top + tall - 52f, wide - 220f, 36f, 13, Skills16Muted, skills16Normal, TextAnchor.MiddleLeft);

                bool hover = closeRect.Contains(Event.current.mousePosition);
                Skills16Fill(closeRect.x, closeRect.y, closeRect.width, closeRect.height, hover ? Skills16Milk : Skills16Btn);
                Skills16Text("CLOSE", closeRect.x, closeRect.y, closeRect.width, closeRect.height, 15, hover ? Skills16Ink : Skills16Milk, skills16Bold, TextAnchor.MiddleCenter);
            }

            if (GUI.Button(closeRect, GUIContent.none, GUIStyle.none))
                Skills16ClosePage();
        }

        void Skills16RefreshPageText()
        {
            skills16UiDirty = false;
            var inv = CultureInfo.InvariantCulture;

            float sum = 0f;
            for (int i = 0; i < Skills16Count; i++) sum += skills16Val[i];
            int overall = Mathf.RoundToInt(sum / Skills16Count);
            skills16HeaderSub = "DAY " + (skills16DayIndex + 1) + "   ·   OVERALL " + overall + "%   ·   " + skills16RoadsDriven + " STREETS";

            for (int i = 0; i < Skills16Count; i++)
            {
                float v = skills16Val[i];
                skills16RowTitle[i] = Skills16TitleOf(i, v);
                skills16RowScore[i] = Mathf.FloorToInt(v) + " / 100";
                skills16RowFx[i] = Skills16EffectLine(i);
                skills16RowNote[i] = "";
            }

            // Show fade status on Stamina and Strength when nearing or past 3 idle days.
            Skills16FadeNote(Skills16Stamina, 0);
            Skills16FadeNote(Skills16Strength, 1);

            skills16BestLines[0] = "Clean drive    " + skills16DayBestCleanKm.ToString("0.00", inv) + " km";
            skills16BestLines[1] = "Top speed    " + Mathf.RoundToInt(skills16DayTopMph) + " mph";
            skills16BestLines[2] = "Distance ridden    " + skills16DayRideKm.ToString("0.00", inv) + " km";
            skills16BestLines[3] = "Sprint & swim    " + Mathf.RoundToInt(skills16DayFootM) + " m";
            skills16BestLines[4] = "Best trade    +$" + Mathf.RoundToInt(skills16DayBestTrade);
            skills16BestLines[5] = "New streets    " + skills16DayNewStreets;
            skills16BestLines[6] = "Photos " + skills16DayPhotos + "   ·   Fights " + skills16DayFights;

            // Pick the closest upcoming 20-point milestone across all eight skills.
            int pick = -1;
            int targetLevel = 100;
            float bestGap = 999f;
            for (int i = 0; i < Skills16Count; i++)
            {
                float v = skills16Val[i];
                if (v >= 100f) continue;
                int next = Mathf.Min(100, ((int)(v / 20f) + 1) * 20);
                float gap = next - v;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    pick = i;
                    targetLevel = next;
                }
            }
            if (pick < 0)
            {
                skills16GoalTitle = "All eight skills mastered";
                skills16GoalFill = 1f;
                skills16GoalBody = "Every title in Amherst is yours.";
                skills16GoalHint = "Keep sprinting and sparring so stamina and strength stay sharp.";
            }
            else
            {
                int tier = Mathf.Clamp(targetLevel / 20, 1, 5);
                float prevFloor = targetLevel - 20f;
                skills16GoalTitle = Skills16Names[pick] + " " + targetLevel + "  —  " + Skills16Titles[pick, tier];
                skills16GoalFill = Mathf.Clamp01((skills16Val[pick] - prevFloor) / 20f);
                int need = Mathf.Max(1, Mathf.CeilToInt(bestGap));
                skills16GoalBody = need + (need == 1 ? " point to go" : " points to go");
                skills16GoalHint = Skills16HowTo[pick];
            }
        }

        void Skills16FadeNote(int skill, int slot)
        {
            if (skills16Val[skill] <= 0f) return;
            double idle = skills16DayClock - skills16LastUsed[slot];
            if (idle >= Skills16FadeWaitDays) skills16RowNote[skill] = "Fading (idle)";
            else if (idle >= Skills16FadeWaitDays - 1.0) skills16RowNote[skill] = "Use soon";
        }

        static string Skills16EffectLine(int skill)
        {
            switch (skill)
            {
                case Skills16Driving: return "Steer assist  +" + Mathf.RoundToInt((SteerHelp - 1f) * 100f) + "%";
                case Skills16Riding: return "Garage repair  -" + Mathf.RoundToInt((1f - RepairDiscount) * 100f) + "%";
                case Skills16Stamina: return "Sprint speed  +" + Mathf.RoundToInt((SprintBoost - 1f) * 100f) + "%";
                case Skills16Strength: return "Punch power  +" + Mathf.RoundToInt((PunchBoost - 1f) * 100f) + "%";
                case Skills16Style: return "Shop prices  -" + Mathf.RoundToInt((1f - ShopDiscount) * 100f) + "%";
                case Skills16Trade: return "Market fee  -" + Mathf.RoundToInt((1f - MarketFee) * 100f) + "%";
                case Skills16Photo: return "Photo pay  +" + Mathf.RoundToInt((PhotoPay - 1f) * 100f) + "%";
                default: return "Fare bonus  +" + Mathf.RoundToInt((FareBonus - 1f) * 100f) + "%";
            }
        }

        static void Skills16Fill(float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Skills16Text(string s, float x, float y, float w, float h, int size, Color color, Font font, TextAnchor align, bool wrap = false)
        {
            if (skills16Label == null) return;
            skills16Label.font = font != null ? font : skills16Normal;
            skills16Label.fontSize = size;
            skills16Label.alignment = align;
            skills16Label.normal.textColor = color;
            skills16Label.wordWrap = wrap;
            GUI.Label(new Rect(x, y, w, h), s ?? "", skills16Label);
        }
    }
}
