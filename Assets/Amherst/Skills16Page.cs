using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

// Skills page and lower-centre level-up line on the 1280x720 virtual canvas.
// Matches the palette, fonts and card style of Dashboard.cs, Menus.cs and Shops15Menu.cs.
namespace Amherst
{
    public sealed partial class Skills16
    {
        static readonly Color Skills16Milk = new Color(1f, .956f, .838f);
        static readonly Color Skills16Gold = new Color(1f, .745f, .234f);
        static readonly Color Skills16Shade = new Color(.018f, .03f, .044f, .88f);

        Font skills16Normal, skills16Bold;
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
            skills16Label = new GUIStyle { clipping = TextClipping.Clip, padding = new RectOffset(), wordWrap = false };
        }

        void Skills16DrawGui()
        {
            if (skills16Open || skills16NoticeLeft <= 0f || Event.current.type != EventType.Repaint) return;

            skills16Scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (skills16Scale <= 0f) return;
            skills16W = Screen.width / skills16Scale;
            skills16H = Screen.height / skills16Scale;

            var keep = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(skills16Scale, skills16Scale, 1f));
            try
            {
                Skills16DrawNotice();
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

        readonly I3Menu i3Skills = new I3Menu();

        void I3BindSkills()
        {
            if (!i3Skills.Open(transform, "Skills16Page", Skills16ClosePage, "0  /  ESC   CLOSE"))
            {
                Skills16ClosePage();
                return;
            }
            var root = i3Skills.Root;
            var summary = root.Q<Label>("summary");
            var list = root.Q("skills-list");
            var ranks = new Label[Skills16Count];
            var scores = new Label[Skills16Count];
            var effects = new Label[Skills16Count];
            var notes = new Label[Skills16Count];
            var bars = new ProgressBar[Skills16Count];
            for (int i = 0; i < Skills16Count; i++)
            {
                var row = new VisualElement();
                row.AddToClassList("skill-row");
                list.Add(row);
                row.Add(new Label(Skills16Names[i]));
                Label AddLabel(string style)
                {
                    var label = new Label();
                    label.AddToClassList(style);
                    row.Add(label);
                    return label;
                }
                ranks[i] = AddLabel("rank");
                scores[i] = AddLabel("score");
                effects[i] = AddLabel("effect");
                notes[i] = AddLabel("note");
                bars[i] = new ProgressBar { highValue = 100f };
                row.Add(bars[i]);
                for (int n = 1; n <= 4; n++)
                {
                    var notch = new VisualElement();
                    notch.AddToClassList("notch");
                    notch.style.left = Length.Percent(n * 20);
                    row.Add(notch);
                }
            }
            var records = root.Q("records");
            var daily = new Label[skills16BestLines.Length];
            for (int i = 0; i < daily.Length; i++)
            {
                daily[i] = new Label();
                records.Add(daily[i]);
            }
            var title = root.Q<Label>("goal-title");
            var progress = root.Q<ProgressBar>("goal-progress");
            var body = root.Q<Label>("goal-body");
            var hint = root.Q<Label>("goal-hint");
            i3Skills.Refresh = () =>
            {
                if (skills16UiDirty)
                {
                    Skills16RefreshPageText();
                    I3Menu.Text(summary, skills16HeaderSub);
                    for (int i = 0; i < Skills16Count; i++)
                    {
                        I3Menu.Text(ranks[i], skills16RowTitle[i]);
                        I3Menu.Text(scores[i], skills16RowScore[i]);
                        I3Menu.Text(effects[i], skills16RowFx[i]);
                        I3Menu.Text(notes[i], skills16RowNote[i]);
                        bars[i].value = skills16Val[i];
                        list[i].EnableInClassList("mastered", skills16Val[i] >= 100f);
                    }
                    for (int i = 0; i < daily.Length; i++) I3Menu.Text(daily[i], skills16BestLines[i]);
                    I3Menu.Text(title, skills16GoalTitle);
                    I3Menu.Text(body, skills16GoalBody);
                    progress.value = skills16GoalFill;
                }
                I3Menu.Text(hint, Pad16.Text(skills16GoalHint));
            };
            i3Skills.Sync();
            root.Q<Button>("close").Focus();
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

        void Skills16Text(string s, float x, float y, float w, float h, int size, Color color, Font font, TextAnchor align)
        {
            if (skills16Label == null) return;
            skills16Label.font = font != null ? font : skills16Normal;
            skills16Label.fontSize = size;
            skills16Label.alignment = align;
            skills16Label.normal.textColor = color;
            skills16Label.wordWrap = false;
            GUI.Label(new Rect(x, y, w, h), s ?? "", skills16Label);
        }
    }
}
