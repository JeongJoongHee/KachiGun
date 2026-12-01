using System.Collections.Generic;
using UnityEngine;

namespace KachiGun
{
    /// <summary>
    /// 12-01 4차 의견 "레드닷이 있을 경우, 해당 씬을 방문 시, 레드닷 사라지게": 빨간 점은 그 창을 열면 꺼지고, 새 까닭이 생기면 다시 켜짐.
    ///   점마다 "지금 켤 까닭"을 번호(Sig)로 만듦: 0 = 까닭 없음 · 하루 입장 = 오늘 날짜 · 받을 보상 = 받을 것 목록의 지문
    ///   창을 열면 그때의 번호를 기억(Visit) → 번호가 바뀌기 전엔 안 켬. 기억은 이 기기에만(PlayerPrefs) — 세이브 칸을 늘리지 않음
    /// </summary>
    public static class Dots
    {
        static SaveData S => SaveData.Cur;
        static GameManager GM => GameManager.I;
        const string Pre = "Kachi.Dot.";
        static readonly Dictionary<string, long> seen = new();

        static long Day => long.TryParse(SaveData.Today, out var d) ? d : 1;
        static long Mix(long h, long v) => unchecked((h * 1000003 + v + 7) & 0x3fffffffffffff);
        static long Hash(string s) { long h = 17; foreach (char c in s ?? "") h = Mix(h, c); return h; }

        /// <summary>그 점을 켤 까닭 (0 = 없음)</summary>
        public static long Sig(string key)
        {
            if (GM == null) return 0;
            long h = 0, a, b;
            switch (key)
            {
                case "gear": return GM.NotesUnseen ? Hash(Tables.LatestNotes) : 0;
                case "mission":
                    for (int i = 0; i < Tables.Missions.Count; i++) if (GM.MissionReady(i)) h = Mix(h, i * 100000 + S.missionTier[i]);
                    return h;
                case "shop": return GM.Unlocked("shop") && GM.AdGemsLeft > 0 ? Day : 0;
                case "shop_free": return GM.Unlocked("shop") && (GM.AdGemsLeft > 0 || GM.AdBulletsLeft > 0 || GM.ShardAdLeft > 0) ? Day : 0;
                case "challenge": return GM.ChallengeChapter;
                case "mine": return GM.MineOpen && S.mineTickets > 0 ? Day : 0;
                case "boss": return GM.BossRaidOpen && S.bossTickets > 0 ? Day : 0;
                case "d_friend": return GM.FriendOpen && S.friendTickets > 0 ? Day : 0;
                case "d_rift": return GM.RiftOpen && S.riftTickets > 0 ? Day : 0;
                case "friend":
                    a = Sig("d_friend"); b = Sig("d_rift");
                    return a == 0 && b == 0 ? 0 : Mix(Mix(1, a), b);
                case "c_friend":
                    if (!GM.FriendOpen) return 0;
                    foreach (var r in Tables.Friends) if (GM.FriendReady(r)) h = Mix(h, r.id * 100 + Stats.FriendLv(r));
                    return h;
                case "c_codex":
                    if (!GM.CodexOpen) return 0;
                    for (int i = 0; i < Tables.Zombies.Count; i++) if (GM.CodexReady(Tables.Zombies[i])) h = Mix(h, i * 100 + GM.CodexClaimed(Tables.Zombies[i].id));
                    for (int i = 0; i < Tables.Research.Count; i++) if (GM.ResearchCan(Tables.Research[i])) h = Mix(h, 100000 + i * 100 + Tactics.ResLv(Tables.Research[i].id));
                    return h;
                case "collection":
                    if (!GM.SkinOpen) return 0;
                    a = Sig("c_friend"); b = Sig("c_codex");
                    return a == 0 && b == 0 ? 0 : Mix(Mix(1, a), b);
                case "relic":
                case "weapon":
                    if (!GM.WeaponOpen || !GM.AnyRelicReady) return 0;
                    h = 1;
                    if (GM.ShardAdLeft > 0) h = Mix(h, Day);
                    if (S.riftShards >= Tables.Ci("Relic_Pull_Cost")) h = Mix(h, 5);
                    foreach (var r in Tables.Relics) if (GM.RelicReady(r)) h = Mix(h, 1000 + r.index * 100 + Tactics.RelicLv(r.index));
                    return h;
                case "event":
                    if (!GM.EventDot) return 0;
                    return Mix(Mix(Mix(1, Sig("e_mission")), Sig("e_mile")), 3);
                case "e_mission":
                    if (!GM.EventMissionDot) return 0;
                    h = 1;
                    for (int d = 1; d <= GM.EventOpenDays; d++) if (GM.EventDayReady(d)) h = Mix(h, DayClaim(d));
                    return h;
                case "e_mile":
                    if (!GM.EventMileDot) return 0;
                    h = 1;
                    foreach (var m in Tables.EventMiles) if (GM.EventMileReady(m.pulls)) h = Mix(h, m.pulls);
                    return h;
                case "survival":
                    if (!GM.SurvOpen) return 0;
                    if (GM.SurvTickets > 0 && S.survivalCleared < GM.SurvTotal) h = Mix(Day, S.survivalCleared);
                    for (int c = 1; c <= Tables.SurvConcepts.Count; c++) if (GM.SurvConceptReady(c)) h = Mix(h, 500 + c);
                    return h;
            }
            if (key.StartsWith("e_day") && int.TryParse(key.Substring(5), out int day)) return GM.EventDayReady(day) ? Mix(1, DayClaim(day)) : 0;
            if (key.StartsWith("relic_") && int.TryParse(key.Substring(6), out int k) && k >= 0 && k < Tables.Relics.Count) return GM.RelicReady(Tables.Relics[k]) ? 1 + Tactics.RelicLv(k) : 0;
            return 0;
        }

        static long DayClaim(int d) => d * 100 + (d - 1 < S.eventClaimed.Count ? S.eventClaimed[d - 1] : 0);

        static long Seen(string key)
        {
            if (seen.TryGetValue(key, out var v)) return v;
            long.TryParse(PlayerPrefs.GetString(Pre + key, "0"), out v);
            return seen[key] = v;
        }

        static void Put(string key, long v)
        {
            if (Seen(key) == v) return;
            seen[key] = v;
            PlayerPrefs.SetString(Pre + key, v.ToString());
        }

        /// <summary>그 점을 켤지 (까닭이 있고, 그 까닭으로는 아직 안 가 봄)</summary>
        public static bool Show(string key)
        {
            long s = Sig(key);
            if (s == 0)
            {
                if (seen.TryGetValue(key, out var v) && v != 0) Put(key, 0);   // 까닭이 사라짐 → 다음에 다시 생기면 켬
                return false;
            }
            return s != Seen(key);
        }

        /// <summary>그 창을 봄 → 점 끔</summary>
        public static void Visit(params string[] keys)
        {
            if (GM == null || keys == null) return;
            foreach (var k in keys) { long s = Sig(k); if (s != 0) Put(k, s); }
        }

        static readonly string[] All = { "gear", "mission", "shop", "shop_free", "challenge", "mine", "boss", "d_friend", "d_rift", "friend", "c_friend", "c_codex", "collection", "relic", "weapon", "event", "e_mission", "e_mile", "survival" };

        /// <summary>처음부터 다시 (세이브 지우기 · 시험)</summary>
        public static void ResetAll()
        {
            seen.Clear();
            foreach (var k in All) PlayerPrefs.DeleteKey(Pre + k);
            for (int i = 0; i < 30; i++) { PlayerPrefs.DeleteKey(Pre + "relic_" + i); PlayerPrefs.DeleteKey(Pre + "e_day" + i); }
        }
    }
}
