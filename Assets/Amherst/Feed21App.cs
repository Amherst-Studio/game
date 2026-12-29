using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // Phone screens (in the phone panel) and banner (in the play HUD) for Quad, the Amherst town feed app.
    // Every member of partial class Homecoming ends with 21.
    public sealed partial class Homecoming
    {
        const int FeedTop21 = 2;
        static readonly string[] FeedCmtLong21 = { "0 comments", "1 comment", "2 comments", "3 comments" };
        static readonly string[] FeedCmtShort21 = { "0", "1", "2", "3" };
        static readonly Color FeedHeartBg21 = new Color(.34f, .13f, .16f);
        static readonly Color FeedPinBg21 = new Color(.28f, .21f, .10f);
        static readonly Color FeedTabOn21 = new Color(.28f, .18f, .42f);
        static readonly Color FeedCardFocus21 = new Color(.145f, .17f, .215f);
        static readonly Color FeedBtnBg21 = new Color(.165f, .195f, .245f);
        static readonly Color FeedGold21 = new Color(.96f, .72f, .24f);
        static readonly Color FeedSoftRed21 = new Color(.95f, .36f, .38f);

        int feedPage21, feedTab21, feedPostUid21, feedReturnFocus21, feedTopUid21;
        float feedBannerLeft21 = 99f;
        int feedBannerAuthor21;
        string feedBannerHead21, feedBannerBody21;
        Texture2D feedHeart21;
        Label feedMeasure21;
        readonly int[] feedPostRowStart21 = new int[Feed21Host.Feed21Cap];
        readonly float[] feedCardY21 = new float[Feed21Host.Feed21Cap];
        readonly float[] feedCardH21 = new float[Feed21Host.Feed21Cap];

        internal int FeedUnread21()
        {
            var h = feed21;
            return h != null && h.feed21Ready ? h.feed21Unread : 0;
        }

        internal void FeedOpened21()
        {
            feedPage21 = 0;
            feedPostUid21 = 0;
            feedTopUid21 = 0;
            var h = feed21;
            if (h == null) return;
            h.Feed21MarkSeen();
            h.Feed21RefreshReminders(this);
        }

        internal int FeedRows21()
        {
            var h = feed21;
            if (h == null || !h.feed21Ready) return FeedTop21;
            if (feedPage21 == 1)
            {
                int idx = FeedResolvePost21(h);
                if (idx < 0) return 1;
                ref readonly var def = ref Feed21Posts.All[h.feed21Items[idx].defId];
                return (def.hasPlace ? 2 : 1) + def.commentCount;
            }
            if (feedTab21 == 1) return FeedTop21 + h.feed21RemCount;
            return FeedRowCount21(h);
        }

        int FeedRowCount21(Feed21Host h)
        {
            int row = FeedTop21;
            for (int i = 0; i < h.feed21Count; i++)
            {
                feedPostRowStart21[i] = row;
                ref readonly var def = ref Feed21Posts.All[h.feed21Items[i].defId];
                row += def.hasPlace ? 3 : 2;
            }
            return row;
        }

        bool FeedFindRow21(Feed21Host h, int row, out int postIdx, out int btnIdx)
        {
            postIdx = -1;
            btnIdx = -1;
            if (row < FeedTop21) return false;
            int cursor = FeedTop21;
            for (int i = 0; i < h.feed21Count; i++)
            {
                ref readonly var def = ref Feed21Posts.All[h.feed21Items[i].defId];
                int span = def.hasPlace ? 3 : 2;
                if (row < cursor + span)
                {
                    postIdx = i;
                    btnIdx = row - cursor;
                    return true;
                }
                cursor += span;
            }
            return false;
        }

        // -1 when the post being read has dropped off the end of the list.
        int FeedResolvePost21(Feed21Host h)
        {
            if (h == null) return -1;
            for (int i = 0; i < h.feed21Count; i++)
                if (h.feed21Items[i].uid == feedPostUid21) return i;
            return -1;
        }

        // A new post went in on top: keep the focus on the card it was on.
        internal void FeedShifted21(int span)
        {
            if (feedTab21 != 0) return;
            if (feedPage21 == 1)
            {
                if (feedReturnFocus21 >= FeedTop21) feedReturnFocus21 += span;
            }
            else if (focus14[(int)Screen14.Feed] >= FeedTop21) focus14[(int)Screen14.Feed] += span;
        }

        internal bool FeedBack21()
        {
            if (Showing14 != Screen14.Feed) return false;
            if (feedPage21 == 1)
            {
                feedPage21 = 0;
                feedPostUid21 = 0;
                feedTopUid21 = 0;
                int maxRow = Mathf.Max(0, FeedRows21() - 1);
                focus14[(int)Screen14.Feed] = Mathf.Clamp(feedReturnFocus21, 0, maxRow);
                if (feedTab21 == 0) feed21?.Feed21MarkSeen();
                return true;
            }
            if (feedTab21 == 1)
            {
                feedTab21 = 0;
                feedTopUid21 = 0;
                focus14[(int)Screen14.Feed] = 0;
                scroll14[(int)Screen14.Feed] = 0;
                feed21?.Feed21MarkSeen();
                return true;
            }
            return false;
        }

        internal void FeedPress21(int row)
        {
            try { FeedPressBody21(row); } catch (Exception e) { FeedFault21(e); }
        }

        void FeedPressBody21(int row)
        {
            var h = feed21;
            if (h == null || !h.feed21Ready) return;
            if (feedPage21 == 1)
            {
                int idx = FeedResolvePost21(h);
                if (idx < 0) return;
                ref readonly var def = ref Feed21Posts.All[h.feed21Items[idx].defId];
                if (row == 0) h.Feed21ToggleHeart(idx);
                else if (row == 1 && def.hasPlace) FeedTriggerPin21(h, idx);
                return;
            }
            if (row == 0)
            {
                feedTab21 = 0;
                feedTopUid21 = 0;
                scroll14[(int)Screen14.Feed] = 0;
                h.Feed21MarkSeen();
                return;
            }
            if (row == 1)
            {
                feedTab21 = 1;
                scroll14[(int)Screen14.Feed] = 0;
                h.Feed21RefreshReminders(this);
                return;
            }
            if (feedTab21 == 1)
            {
                int k = row - FeedTop21;
                if ((uint)k < (uint)h.feed21RemCount)
                {
                    var rem = h.feed21Rems[k];
                    FeedPin21(rem.pos, rem.title);
                }
                return;
            }
            if (!FeedFindRow21(h, row, out int postIdx, out int btnIdx)) return;
            if (btnIdx == 0) h.Feed21ToggleHeart(postIdx);
            else if (btnIdx == 1)
            {
                feedReturnFocus21 = row;
                feedPostUid21 = h.feed21Items[postIdx].uid;
                feedPage21 = 1;
                focus14[(int)Screen14.Feed] = 0;
                scroll14[(int)Screen14.Feed] = 0;
            }
            else if (btnIdx == 2) FeedTriggerPin21(h, postIdx);
        }

        void FeedTriggerPin21(Feed21Host h, int postIdx)
        {
            if ((uint)postIdx >= (uint)h.feed21Count) return;
            int defId = h.feed21Items[postIdx].defId;
            ref readonly var def = ref Feed21Posts.All[defId];
            if (!def.hasPlace) return;
            if (h.Feed21FindsDone(defId)) { Tell("You already found everything there", 2.8f); return; }
            Vector2 pos = h.Feed21ResolvePlace(defId);
            FeedPin21(pos, def.placeName);
        }

        internal void FeedDraw21()
        {
            try { FeedDrawBody21(); } catch (Exception e) { FeedFault21(e); }
        }

        void FeedDrawBody21()
        {
            FeedEnsureHeart21();
            var h = feed21;
            Head14(feedPage21 == 1 ? "Replies" : "Quad");
            if (h == null || !h.feed21Ready)
            {
                Word14("Quad is offline", 0, 200, SheetWide14, 24, 13, Dim14, false, TextAnchor.MiddleCenter);
                return;
            }
            if (feedPage21 == 1)
            {
                FeedDrawDetail21(h);
                return;
            }
            int f = focus14[(int)Screen14.Feed];
            FeedDrawTab21(0, 10, 66, "Feed", f == 0, feedTab21 == 0);
            FeedDrawTab21(1, 120, 66, h.Feed21RemTabText(), f == 1, feedTab21 == 1);
            if (feedTab21 == 1) FeedDrawReminders21(h);
            else FeedDrawFeedList21(h);
        }

        void FeedDrawTab21(int row, float x, float y, string label, bool focused, bool active)
        {
            Block14(x, y, 106, 24, 8, active ? FeedTabOn21 : Card14);
            if (focused) Block14(x, y, 106, 24, 8, new Color(1, 1, 1, .75f), null, 1.3f);
            Word14(label, x + 4, y, 98, 24, 10.5f, active || focused ? White14 : Dim14, true, TextAnchor.MiddleCenter);
            Touch14(row, x, y, 106, 24);
        }

        // Text heights in phone points, from a hidden label that is styled like the ones on the glass.
        float FeedHeight21(string text, float size, float least)
        {
            if (feedMeasure21 == null || feedMeasure21.parent != i5bApp.parent)
            {
                feedMeasure21 = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
                feedMeasure21.style.visibility = Visibility.Hidden;
                feedMeasure21.style.whiteSpace = WhiteSpace.PreWrap;
                i5bApp.parent.Add(feedMeasure21);
            }
            feedMeasure21.style.fontSize = size;
            var sized = feedMeasure21.MeasureTextSize(text, 200f, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);
            return Mathf.Max(least, sized.y + 4f);
        }

        void FeedMeasureEntry21(Feed21Host.Entry e)
        {
            if (e.layoutUnit == 1) return;
            ref readonly var def = ref Feed21Posts.All[e.defId];
            e.textH = FeedHeight21(def.text, 11.5f, 16f);
            for (int c = 0; c < def.commentCount && c < 3; c++)
                e.cmtH[c] = FeedHeight21(Feed21Posts.Comments[def.commentStart + c].text, 11f, 15f);
            // A label that was only just attached has no font yet: measure again next frame.
            if (feedMeasure21.resolvedStyle.fontSize > 0f && e.textH > 16f) e.layoutUnit = 1;
        }

        void FeedDrawFeedList21(Feed21Host h)
        {
            const float top = 96f;
            float room = SheetHigh14 - top - 18f;
            int f = focus14[(int)Screen14.Feed];

            // Lay out cards vertically (newest first at index 0).
            float cursorY = 2f;
            int rowCursor = FeedTop21;
            int focusCard = -1;
            for (int i = 0; i < h.feed21Count; i++)
            {
                var e = h.feed21Items[i];
                FeedMeasureEntry21(e);
                ref readonly var def = ref Feed21Posts.All[e.defId];
                int span = def.hasPlace ? 3 : 2;
                feedPostRowStart21[i] = rowCursor;
                if (f >= rowCursor && f < rowCursor + span) focusCard = i;
                rowCursor += span;
                feedCardY21[i] = cursorY;
                float ch = 73f + e.textH;
                feedCardH21[i] = ch;
                cursorY += ch + 8f;
            }

            float want = 0f;
            if (focusCard >= 0)
                want = Mathf.Clamp(feedCardY21[focusCard] + feedCardH21[focusCard] * .5f - room * .45f, 0f, Mathf.Max(0f, cursorY - room));
            ref float roll = ref scroll14[(int)Screen14.Feed];
            // Posts that arrived since the last drawing: the view stays where it was and glides from there.
            int topUid = h.feed21Count > 0 ? h.feed21Items[0].uid : 0;
            if (feedTopUid21 != 0 && topUid != feedTopUid21)
            {
                int k = 0;
                while (k < h.feed21Count && h.feed21Items[k].uid != feedTopUid21) k++;
                if (k < h.feed21Count) roll += feedCardY21[k] - feedCardY21[0];
            }
            feedTopUid21 = topUid;
            roll = Mathf.Lerp(roll, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));

            Open14(0, top, SheetWide14, room);
            if (h.feed21Count == 0)
            {
                Word14("No posts yet", 0, 30, SheetWide14, 24, 12.5f, Dim14, false, TextAnchor.MiddleCenter);
                I5bEndViewport();
                return;
            }

            for (int i = 0; i < h.feed21Count; i++)
            {
                float y = feedCardY21[i] - roll;
                float ch = feedCardH21[i];
                if (y + ch < -6f || y > room + 6f) continue;

                var e = h.feed21Items[i];
                ref readonly var def = ref Feed21Posts.All[e.defId];
                var who = Feed21Posts.Cast[def.author];
                int r0 = feedPostRowStart21[i];
                bool cardFocused = i == focusCard;

                Block14(10, y, SheetWide14 - 20, ch, 12, cardFocused ? FeedCardFocus21 : Card14);
                FeedAvatar21(def.author, 18, y + 8, 26, 10.5f);
                Word14(who.name, 50, y + 7, 124, 15, 11.5f, White14, true);
                Word14(h.Feed21AgeText(i), 174, y + 7, 44, 15, 9.5f, Dim14, false, TextAnchor.MiddleRight);
                Word14(who.handle, 50, y + 21, 168, 13, 9.5f, Dim14);
                Word14(def.text, 18, y + 38, 200, e.textH, 11.5f, White14, false, TextAnchor.UpperLeft, true);

                float by = y + 43f + e.textH;
                bool hitOk = by + 11f >= 0f && by + 11f <= room;
                int cCount = Mathf.Clamp(def.commentCount, 0, 3);

                // Heart button
                FeedDrawAction21(hitOk ? r0 : -1, 16, by, 46, 22, feedHeart21,
                    e.liked ? FeedSoftRed21 : Dim14, e.heartText,
                    e.liked ? FeedHeartBg21 : FeedBtnBg21, e.liked ? White14 : Dim14, f == r0);

                if (def.hasPlace)
                {
                    // Comments button (compact) + Take me there button
                    FeedDrawAction21(hitOk ? r0 + 1 : -1, 66, by, 42, 22, Icons14.Chat,
                        Dim14, FeedCmtShort21[cCount], FeedBtnBg21, Dim14, f == r0 + 1);
                    FeedDrawAction21(hitOk ? r0 + 2 : -1, 112, by, 108, 22, Icons14.Pin,
                        FeedGold21, "Take me there", FeedPinBg21, White14, f == r0 + 2);
                }
                else
                {
                    // Comments button (full label)
                    FeedDrawAction21(hitOk ? r0 + 1 : -1, 66, by, 98, 22, Icons14.Chat,
                        Dim14, FeedCmtLong21[cCount], FeedBtnBg21, Dim14, f == r0 + 1);
                }
            }
            I5bEndViewport();
        }

        void FeedDrawReminders21(Feed21Host h)
        {
            const float top = 96f;
            const float step = 74f;
            float room = SheetHigh14 - top - 18f;
            int f = focus14[(int)Screen14.Feed];
            int count = h.feed21RemCount;

            float want = f >= FeedTop21 ? Mathf.Clamp((f - FeedTop21) * step - room * .4f, 0f, Mathf.Max(0f, count * step - room)) : 0f;
            ref float roll = ref scroll14[(int)Screen14.Feed];
            roll = Mathf.Lerp(roll, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));

            Open14(0, top, SheetWide14, room);
            if (count == 0)
            {
                Word14("All caught up for today", 0, 30, SheetWide14, 24, 12.5f, Dim14, false, TextAnchor.MiddleCenter);
                I5bEndViewport();
                return;
            }
            for (int i = 0; i < count; i++)
            {
                float y = 2f + i * step - roll;
                if (y + 68f < -4f || y > room + 4f) continue;
                int row = FeedTop21 + i;
                var rem = h.feed21Rems[i];
                bool on = f == row;
                Block14(10, y, SheetWide14 - 20, 68, 12, on ? Lit14 : Card14);
                if (on) Block14(10, y, SheetWide14 - 20, 68, 12, new Color(1, 1, 1, .65f), null, 1.3f);
                if (y + 34f >= 0f && y + 34f <= room) Touch14(row, 10, y, SheetWide14 - 20, 68);

                Color badge = rem.kind == Feed21Host.RemMission ? AppColor14[2] :
                              rem.kind == Feed21Host.RemTill ? Green14 :
                              rem.kind == Feed21Host.RemHome ? AppColor14[8] : Blue14;
                Texture2D icon = rem.kind == Feed21Host.RemTill ? Icons14.Market :
                                 rem.kind == Feed21Host.RemRace ? Icons14.Wheel : Icons14.Pin;
                Block14(18, y + 20, 28, 28, 14, badge, Icons14.Shade);
                Mark14(icon, 24, y + 26, 16, Color.white);
                Word14(rem.title, 54, y + 3, SheetWide14 - 86, 32, 12f, White14, true, TextAnchor.MiddleLeft, true);
                Word14(rem.sub, 54, y + 35, SheetWide14 - 86, 30, 10.5f, Dim14, false, TextAnchor.MiddleLeft, true);
                Mark14(Icons14.Next, SheetWide14 - 30, y + 27, 12, Dim14);
            }
            I5bEndViewport();
        }

        void FeedDrawDetail21(Feed21Host h)
        {
            int idx = FeedResolvePost21(h);
            if (idx < 0)
            {
                Word14("Post unavailable", 0, 140, SheetWide14, 24, 12.5f, Dim14, false, TextAnchor.MiddleCenter);
                return;
            }
            var e = h.feed21Items[idx];
            FeedMeasureEntry21(e);
            ref readonly var def = ref Feed21Posts.All[e.defId];
            var who = Feed21Posts.Cast[def.author];

            const float top = 66f;
            float room = SheetHigh14 - top - 18f;
            int f = focus14[(int)Screen14.Feed];

            float postH = 46f + e.textH + (def.hasPlace ? 16f : 0f);
            float btnY = 4f + postH + 6f;
            float cmtStartY = btnY + 32f + 22f;
            float totalH = cmtStartY;
            float focusTargetY = 0f;
            int firstCmtRow = def.hasPlace ? 2 : 1;
            for (int c = 0; c < def.commentCount && c < 3; c++)
            {
                float ch = 40f + e.cmtH[c];
                if (f == firstCmtRow + c) focusTargetY = totalH + ch * .5f;
                totalH += ch + 6f;
            }

            float want = f < firstCmtRow ? 0f : Mathf.Clamp(focusTargetY - room * .55f, 0f, Mathf.Max(0f, totalH - room));
            ref float roll = ref scroll14[(int)Screen14.Feed];
            roll = Mathf.Lerp(roll, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));

            Open14(0, top, SheetWide14, room);
            float y = 4f - roll;

            // Main post card
            Block14(10, y, SheetWide14 - 20, postH, 12, Card14);
            FeedAvatar21(def.author, 18, y + 8, 28, 11f);
            Word14(who.name, 52, y + 7, 122, 16, 12f, White14, true);
            Word14(h.Feed21AgeText(idx), 174, y + 7, 44, 16, 9.5f, Dim14, false, TextAnchor.MiddleRight);
            Word14(who.handle, 52, y + 22, 166, 13, 9.5f, Dim14);
            Word14(def.text, 18, y + 40, 200, e.textH, 11.5f, White14, false, TextAnchor.UpperLeft, true);
            if (def.hasPlace)
            {
                Mark14(Icons14.Pin, 18, y + 42f + e.textH, 11, FeedGold21);
                Word14(def.placeName, 33, y + 40f + e.textH, 184, 15, 10f, FeedGold21, true);
            }

            // Action buttons row
            float ay = btnY - roll;
            bool actHit = ay + 13f >= 0f && ay + 13f <= room;
            if (def.hasPlace)
            {
                FeedDrawAction21(actHit ? 0 : -1, 10, ay, 98, 26, feedHeart21,
                    e.liked ? FeedSoftRed21 : Dim14, e.heartDetail,
                    e.liked ? FeedHeartBg21 : Card14, White14, f == 0);
                FeedDrawAction21(actHit ? 1 : -1, 114, ay, 112, 26, Icons14.Pin,
                    FeedGold21, "Take me there", FeedPinBg21, White14, f == 1);
            }
            else
            {
                FeedDrawAction21(actHit ? 0 : -1, 10, ay, SheetWide14 - 20, 26, feedHeart21,
                    e.liked ? FeedSoftRed21 : Dim14, e.heartDetail,
                    e.liked ? FeedHeartBg21 : Card14, White14, f == 0);
            }

            // Comments header & cards
            float cy = btnY + 34f - roll;
            Word14(FeedCmtLong21[Mathf.Clamp(def.commentCount, 0, 3)], 14, cy, 200, 16, 10.5f, Dim14, true);
            cy += 20f;
            for (int c = 0; c < def.commentCount && c < 3; c++)
            {
                ref readonly var cmt = ref Feed21Posts.Comments[def.commentStart + c];
                var cw = Feed21Posts.Cast[cmt.author];
                float ch = 40f + e.cmtH[c];
                int crow = firstCmtRow + c;
                bool on = f == crow;
                if (cy + ch >= -6f && cy <= room + 6f)
                {
                    Block14(10, cy, SheetWide14 - 20, ch, 10, on ? FeedCardFocus21 : Card14);
                    if (on) Block14(10, cy, SheetWide14 - 20, ch, 10, new Color(1, 1, 1, .45f), null, 1.1f);
                    if (cy + ch * .5f >= 0f && cy + ch * .5f <= room) Touch14(crow, 10, cy, SheetWide14 - 20, ch);
                    FeedAvatar21(cmt.author, 18, cy + 7, 22, 9f);
                    Word14(cw.name, 46, cy + 6, 172, 14, 11f, White14, true);
                    Word14(cw.handle, 46, cy + 19, 172, 12, 9f, Dim14);
                    Word14(cmt.text, 18, cy + 33, 200, e.cmtH[c], 11f, White14, false, TextAnchor.UpperLeft, true);
                }
                cy += ch + 6f;
            }
            I5bEndViewport();
        }

        void FeedAvatar21(int author, float x, float y, float size, float letterSize)
        {
            var who = Feed21Posts.Cast[Mathf.Clamp(author, 0, Feed21Posts.Cast.Length - 1)];
            Block14(x, y, size, size, size * .5f, who.color, Icons14.Shade);
            Word14(who.initials, x, y, size, size, letterSize, White14, true, TextAnchor.MiddleCenter);
        }

        void FeedDrawAction21(int row, float x, float y, float w, float h, Texture2D icon, Color iconCol, string text, Color bg, Color textCol, bool focused)
        {
            Block14(x, y, w, h, 7, focused ? Lit14 : bg);
            if (focused) Block14(x, y, w, h, 7, new Color(1, 1, 1, .75f), null, 1.3f);
            float isize = 11f;
            if (icon != null) Mark14(icon, x + 5f, y + (h - isize) * .5f, isize, iconCol);
            Word14(text, x + 19f, y, w - 22f, h, 9.8f, focused ? White14 : textCol, true);
            if (row >= 0) Touch14(row, x, y, w, h);
        }

        void FeedEnsureHeart21()
        {
            if (feedHeart21 != null) return;
            const int N = 64;
            var pixels = new Color32[N * N];
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    float x = (i + .5f) / N * 2f - 1f;
                    float y = (j + .5f) / N * 2f - 1f;
                    float px = Mathf.Abs(x) * .72f;
                    float py = (y + .68f) * .72f;
                    float d;
                    if (px + py > 1f)
                    {
                        float dx = px - .25f, dy = py - .75f;
                        d = Mathf.Sqrt(dx * dx + dy * dy) - .35355339f;
                    }
                    else
                    {
                        float ax = px, ay = py - 1f;
                        float m = .5f * Mathf.Max(px + py, 0f);
                        float bx = px - m, by = py - m;
                        float d2 = Mathf.Min(ax * ax + ay * ay, bx * bx + by * by);
                        d = Mathf.Sqrt(d2) * (px < py ? -1f : 1f);
                    }
                    float a = Mathf.Clamp01(.5f - d * N * .5f);
                    pixels[j * N + i] = new Color32(255, 255, 255, (byte)(255f * a));
                }
            }
            feedHeart21 = new Texture2D(N, N, TextureFormat.RGBA32, true)
            {
                name = "Feed21 heart",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            feedHeart21.SetPixels32(pixels);
            feedHeart21.Apply(true, true);
        }

        internal void FeedDropArt21()
        {
            if (feedHeart21 != null) { Destroy(feedHeart21); feedHeart21 = null; }
        }

        internal void FeedBannerTick21()
        {
            try { FeedBannerTickBody21(); } catch (Exception e) { FeedFault21(e); }
        }

        void FeedBannerTickBody21()
        {
            var h = feed21;
            if (h == null) { feedBannerBody21 = null; return; }
            // A mission accepted on the next frame must not discard the waiting post.
            if (QueueBanners36)
            {
                if (h.feed21BannerPending)
                {
                    banners36.Enqueue((null, h.feed21BannerBody, h.feed21BannerHead, h.feed21BannerAuthor));
                    h.feed21BannerPending = false;
                }
                if (!HoldNotices36) feedBannerLeft21 += Valley.Dt > 0 ? Valley.Dt : Valley.RealDt;
                return;
            }
            // Another banner, a wanted level or a mission: nothing starts, and one that is up slides out.
            bool other = banner14 != null && bannerTime14 <= 6.2f || market15BannerShown != null && market15BannerLeft <= 6.2f;
            bool quiet = StreetStars > 0 || FeedInMission21;
            if (h.feed21BannerPending && (up14 || quiet)) h.feed21BannerPending = false;
            if (h.feed21BannerPending && !other)
            {
                h.feed21BannerPending = false;
                feedBannerAuthor21 = h.feed21BannerAuthor;
                feedBannerHead21 = h.feed21BannerHead;
                feedBannerBody21 = h.feed21BannerBody;
                feedBannerLeft21 = 0f;
                if (!silent14) voice14?.Chime();
            }
            if ((other || quiet) && feedBannerLeft21 < 5.95f) feedBannerLeft21 = 5.95f;
            feedBannerLeft21 += Valley.Dt > 0 ? Valley.Dt : Valley.RealDt;
        }

        internal void FeedDrawBanner21()
        {
            try { FeedDrawBannerBody21(); } catch (Exception e) { FeedFault21(e); }
        }

        void FeedDrawBannerBody21()
        {
            if (feed21 == null || feedBannerBody21 == null || feedBannerLeft21 > 6.2f || up14) return;
            float t = Mathf.Clamp01(feedBannerLeft21 * 4f) * Mathf.Clamp01((6.2f - feedBannerLeft21) * 4f);
            t = t * t * (3f - 2f * t);
            float w = 318f, h = 78f, x = W - w * t - 26f * t, y = BannerTop88;
            i4Layer.Block(x, y + 3f, w, h, 17f, new Color(0, 0, 0, .25f));
            i4Layer.Block(x, y, w, h, 16f, new Color(.05f, .062f, .085f, .95f));
            var who = Feed21Posts.Cast[Mathf.Clamp(feedBannerAuthor21, 0, Feed21Posts.Cast.Length - 1)];
            i4Layer.Block(x + 12f, y + 20f, 38f, 38f, 19f, who.color, Icons14.Shade);
            i4Layer.Word(who.initials, x + 12f, y + 20f, 38f, 38f, 15f, White14, "heavy", TextAnchor.MiddleCenter);
            i4Layer.Word(feedBannerHead21, x + 60f, y + 7f, 170f, 18f, 12.5f, White14, "heavy");
            i4Layer.Word(Pad16.Text(Pad16Hints.Either("{Phone} phone","{Raise} phone")), x + w - 86f, y + 7f, 72f, 18f, 10.5f, Dim14, "heavy", TextAnchor.MiddleRight);
            i4Layer.Word(feedBannerBody21, x + 60f, y + 23f, w - 74f, 50f, 11.5f, White14, null, TextAnchor.UpperLeft, true);
        }
    }
}
