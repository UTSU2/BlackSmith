using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlackSmith.Crafting
{
    /// <summary>박자 조각 안의 원 하나.</summary>
    [Serializable]
    public struct ForgeNote
    {
        [Tooltip("조각 안의 칸 번호(0부터).")]
        public int slot;
        [Tooltip("원 생성 영역(spawnArea) 안의 비율 위치. 왼쪽 아래 (0,0), 오른쪽 위 (1,1).")]
        public Vector2 position;
    }

    /// <summary>
    /// 단조 박자 조각. Resources/Forge/Patterns에 넣으면 코드 수정 없이 나온다.
    /// 시간이 아니라 칸으로 적고, 한 칸의 길이는 난이도가 정한다. 규칙은 ForgeRhythm.Validate 참고.
    /// </summary>
    [CreateAssetMenu(menuName = "BlackSmith/Forge Pattern", fileName = "pattern")]
    public class ForgePatternData : ScriptableObject
    {
        [Range(1, 10)] [SerializeField] private int minDifficulty = 1;
        [Range(1, 10)] [SerializeField] private int maxDifficulty = 10;
        [Tooltip("조각의 칸 수. 경계에서 연타가 길어지지 않게 마지막 칸은 비워 둔다.")]
        [Min(1)] [SerializeField] private int length = 3;
        [Tooltip("원 목록. 칸 번호 오름차순.")]
        [SerializeField] private List<ForgeNote> notes = new List<ForgeNote>();

        public int MinDifficulty => minDifficulty;
        public int MaxDifficulty => maxDifficulty;
        public int Length => length;
        public IReadOnlyList<ForgeNote> Notes => notes;
    }
}
