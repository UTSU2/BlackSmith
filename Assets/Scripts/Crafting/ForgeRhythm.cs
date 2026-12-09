using System.Collections.Generic;
using UnityEngine;

namespace BlackSmith.Crafting
{
    /// <summary>이어 붙인 결과의 원 하나: 전체 칸 번호와 게임 공간 위치.</summary>
    public struct ForgeBeat
    {
        public int Slot;
        public Vector2 Position;
    }

    /// <summary>
    /// 박자 조각을 검사하고 이어 붙인다. 상태 없는 순수 로직.
    /// </summary>
    public static class ForgeRhythm
    {
        private const float MinDensity = 2f / 3f;

        /// <summary>한 칸의 길이(초).</summary>
        public static float SlotDuration(ForgeSettings settings, int difficulty)
        {
            return CraftDifficulty.CurveLerp(settings.spawnInterval, settings.spawnIntervalAtMax, difficulty) * settings.slotRatio;
        }

        public static bool Validate(ForgePatternData pattern, ForgeSettings settings, out string reason)
        {
            reason = null;
            if (pattern == null) reason = "조각이 없음";
            else if (pattern.Notes == null || pattern.Notes.Count == 0) reason = "원이 없음";
            else if (pattern.Length < 1) reason = "칸 수가 1보다 작음";
            else if (pattern.MaxDifficulty < pattern.MinDifficulty) reason = "최대 난이도가 최소 난이도보다 낮음";
            else if (pattern.Notes.Count < pattern.Length * MinDensity - 0.001f) reason = "쉬는 칸이 1/3보다 많음";
            if (reason != null) return false;

            int previous = -1;
            foreach (ForgeNote note in pattern.Notes)
            {
                if (note.slot <= previous || note.slot >= pattern.Length)
                {
                    reason = "칸 번호가 범위 밖이거나 오름차순이 아님";
                    return false;
                }
                previous = note.slot;
                if (note.position.x < 0f || note.position.x > 1f || note.position.y < 0f || note.position.y > 1f)
                {
                    reason = "위치가 0~1 밖";
                    return false;
                }
            }

            // 함께 보이는 원이 가장 많은 최대 난이도 기준으로 겹침을 본다.
            List<ForgeBeat> placed = new List<ForgeBeat>();
            foreach (ForgeNote note in pattern.Notes)
            {
                ForgeBeat beat = ToBeat(note, 0, settings);
                if (Overlaps(beat, placed, settings, pattern.MaxDifficulty))
                {
                    reason = "함께 보이는 원이 겹침";
                    return false;
                }
                placed.Add(beat);
            }
            return true;
        }

        /// <summary>난이도에 맞는 조각을 무작위로 이어 붙여 원 count개를 만든다. 쓸 조각이 없으면 null.</summary>
        public static List<ForgeBeat> Build(IReadOnlyList<ForgePatternData> patterns, ForgeSettings settings,
            int difficulty, int count, System.Random random)
        {
            if (patterns == null) return null;

            List<ForgePatternData> usable = new List<ForgePatternData>();
            foreach (ForgePatternData pattern in patterns)
            {
                if (!Validate(pattern, settings, out string reason))
                {
                    string name = pattern != null ? pattern.name : "(null)";
                    Debug.LogWarning($"단조 박자 조각 '{name}'을(를) 건너뜁니다: {reason}");
                    continue;
                }
                if (difficulty >= pattern.MinDifficulty && difficulty <= pattern.MaxDifficulty) usable.Add(pattern);
            }
            if (usable.Count == 0) return null;

            List<ForgeBeat> beats = new List<ForgeBeat>(count);
            List<ForgePatternData> candidates = new List<ForgePatternData>();
            List<ForgePatternData> clear = new List<ForgePatternData>();
            ForgePatternData last = null;
            int offset = 0;
            while (beats.Count < count)
            {
                // 직전 조각은 빼고, 그중 경계에서 겹치지 않는 것을 우선한다.
                candidates.Clear();
                foreach (ForgePatternData pattern in usable)
                {
                    if (pattern != last || usable.Count == 1) candidates.Add(pattern);
                }
                clear.Clear();
                foreach (ForgePatternData pattern in candidates)
                {
                    if (!ClashesWith(pattern, offset, beats, settings, difficulty)) clear.Add(pattern);
                }
                List<ForgePatternData> pool = clear.Count > 0 ? clear : candidates;
                last = pool[random.Next(pool.Count)];

                foreach (ForgeNote note in last.Notes)
                {
                    if (beats.Count >= count) break;
                    beats.Add(ToBeat(note, offset, settings));
                }
                offset += last.Length;
            }
            return beats;
        }

        private static ForgeBeat ToBeat(ForgeNote note, int offset, ForgeSettings settings)
        {
            Rect area = settings.spawnArea;
            return new ForgeBeat
            {
                Slot = offset + note.slot,
                Position = area.min + Vector2.Scale(note.position, area.size),
            };
        }

        private static bool ClashesWith(ForgePatternData pattern, int offset, List<ForgeBeat> placed,
            ForgeSettings settings, int difficulty)
        {
            foreach (ForgeNote note in pattern.Notes)
            {
                if (Overlaps(ToBeat(note, offset, settings), placed, settings, difficulty)) return true;
            }
            return false;
        }

        private static bool Overlaps(ForgeBeat beat, List<ForgeBeat> placed, ForgeSettings settings, int difficulty)
        {
            float slot = SlotDuration(settings, difficulty);
            float visible = CraftDifficulty.CurveLerp(settings.shrinkDuration, settings.shrinkDurationAtMax, difficulty)
                + settings.GoodWindow;
            float minDistance = settings.targetRadius * 2f;
            foreach (ForgeBeat other in placed)
            {
                if (Mathf.Abs(beat.Slot - other.Slot) * slot >= visible) continue;
                if ((beat.Position - other.Position).magnitude < minDistance) return true;
            }
            return false;
        }
    }
}
