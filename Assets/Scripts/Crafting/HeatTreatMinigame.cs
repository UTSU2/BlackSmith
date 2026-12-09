using System;
using UnityEngine;

namespace BlackSmith.Crafting
{
    /// <summary>
    /// 열처리 미니게임 설정. 난이도별 변화는 docs/GameDesign.md §4를 따른다. 시간은 초 단위다.
    /// </summary>
    [Serializable]
    public class HeatTreatSettings
    {
        [Tooltip("칼날 색이 변하기 시작하기까지의 대기 시간.")]
        [Min(0f)] public float startDelay = 0.3f;
        [Tooltip("난이도 1에서 담그기 알맞은 색(주황)이 되기까지의 시간. 곡선(지수 2)으로 짧아진다.")]
        [Min(0.1f)] public float heatTime = 1.5f;
        [Tooltip("난이도 10에서 주황이 되기까지의 시간.")]
        [Min(0.1f)] public float heatTimeAtMax = 0.9f;
        [Tooltip("난이도 1에서 김이 거의 사라지기까지의 시간. 곡선(지수 2)으로 짧아진다.")]
        [Min(0.1f)] public float coolTime = 1.5f;
        [Tooltip("난이도 10에서 김이 거의 사라지기까지의 시간.")]
        [Min(0.1f)] public float coolTimeAtMax = 0.9f;
        [Tooltip("위 두 시간의 랜덤 폭(비율). 0.25면 ±25%. 박자를 외우지 못하게 한다.")]
        [Range(0f, 0.9f)] public float timeJitter = 0.25f;
        [Tooltip("난이도 1에서 완벽으로 치는 오차(±초). 곡선(지수 2)으로 줄어든다.")]
        [Min(0.01f)] public float perfectWindow = 0.25f;
        [Tooltip("난이도 10에서 완벽으로 치는 오차.")]
        [Min(0.01f)] public float perfectWindowAtMax = 0.1f;
        [Tooltip("완벽 폭보다 이만큼 더 벗어나도 절반 점수.")]
        [Min(0f)] public float goodMargin = 0.2f;
        [Tooltip("두 번째 판정 뒤 결과를 보여주고 끝나기까지 기다리는 시간.")]
        [Min(0f)] public float endDelay = 0.6f;
    }

    public enum QuenchPhase
    {
        /// <summary>달궈진 칼날의 색이 변한다. 아래로 밀면 담근다.</summary>
        Heating,
        /// <summary>물속에서 김이 잦아든다. 위로 밀면 꺼낸다.</summary>
        Cooling,
        Done
    }

    /// <summary>
    /// 열처리(담금질): 칼날이 알맞은 색일 때 아래로 밀어 담그고, 김이 거의 사라질 때 위로 밀어 꺼낸다.
    /// 판정마다 1 / 0.5 / 0이고 완성도는 두 판정의 평균이다. 알맞은 시각의 두 배가 지나면 저절로 넘어가며 0점이다.
    /// 순수 로직이라 시간(Tick)과 민 방향(HandleSwipe)만 받고, 그리는 건 HeatTreatMinigameView가 한다.
    /// 방향은 -1이 아래, +1이 위다.
    /// </summary>
    public class HeatTreatMinigame : ICraftStageGame
    {
        private readonly HeatTreatSettings settings;
        private readonly System.Random random;
        private float phaseTime;
        private float perfectWindow;
        private float heatTarget;
        private float coolTarget;
        private float scoreSum;

        public event Action<float> Completed;

        /// <summary>담그기나 꺼내기가 판정됐을 때. 인자는 1 / 0.5 / 0. 효과음 등 연출용이다.</summary>
        public event Action<float> Judged;

        public HeatTreatMinigame(HeatTreatSettings settings, int? seed = null)
        {
            this.settings = settings ?? new HeatTreatSettings();
            random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public bool IsRunning { get; private set; }
        public HeatTreatSettings Settings => settings;
        public QuenchPhase Phase { get; private set; }

        /// <summary>
        /// 지금 단계의 진행도. 1이면 알맞은 순간이고 2면 저절로 넘어간다. 시작 대기 중에는 0이다.
        /// </summary>
        public float Progress
        {
            get
            {
                if (Phase == QuenchPhase.Heating) return Mathf.Max(0f, phaseTime) / heatTarget;
                return Phase == QuenchPhase.Cooling ? phaseTime / coolTarget : 0f;
            }
        }

        /// <summary>담근 순간의 가열 진행도. (연출용)</summary>
        public float PlungedProgress { get; private set; }

        public float Completeness => scoreSum * 0.5f;

        public void Begin(int difficulty)
        {
            heatTarget = Jitter(CraftDifficulty.CurveLerp(settings.heatTime, settings.heatTimeAtMax, difficulty));
            coolTarget = Jitter(CraftDifficulty.CurveLerp(settings.coolTime, settings.coolTimeAtMax, difficulty));
            perfectWindow = CraftDifficulty.CurveLerp(settings.perfectWindow, settings.perfectWindowAtMax, difficulty);

            Phase = QuenchPhase.Heating;
            phaseTime = -settings.startDelay;
            PlungedProgress = 0f;
            scoreSum = 0f;
            IsRunning = true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning) return;

            phaseTime += deltaTime;
            if (Phase == QuenchPhase.Heating)
            {
                if (phaseTime >= heatTarget * 2f) Plunge(0f);
            }
            else if (Phase == QuenchPhase.Cooling)
            {
                if (phaseTime >= coolTarget * 2f) PullOut(0f);
            }
            else if (phaseTime >= settings.endDelay)
            {
                IsRunning = false;
                Completed?.Invoke(Completeness);
            }
        }

        /// <summary>민 방향(-1 아래, +1 위)을 처리한다. 지금 단계와 맞지 않는 방향은 무시한다.</summary>
        public void HandleSwipe(int direction)
        {
            if (!IsRunning) return;

            if (Phase == QuenchPhase.Heating && direction < 0 && phaseTime > 0f) Plunge(Score(phaseTime - heatTarget));
            else if (Phase == QuenchPhase.Cooling && direction > 0) PullOut(Score(phaseTime - coolTarget));
        }

        public void Cancel()
        {
            IsRunning = false;
        }

        private float Score(float error)
        {
            float distance = Mathf.Abs(error);
            if (distance <= perfectWindow) return 1f;
            return distance <= perfectWindow + settings.goodMargin ? 0.5f : 0f;
        }

        private void Plunge(float score)
        {
            PlungedProgress = Progress;
            Phase = QuenchPhase.Cooling;
            phaseTime = 0f;
            Add(score);
        }

        private void PullOut(float score)
        {
            Phase = QuenchPhase.Done;
            phaseTime = 0f;
            Add(score);
        }

        private void Add(float score)
        {
            scoreSum += score;
            Judged?.Invoke(score);
        }

        private float Jitter(float value)
        {
            return value * (1f + ((float)random.NextDouble() * 2f - 1f) * settings.timeJitter);
        }
    }
}
