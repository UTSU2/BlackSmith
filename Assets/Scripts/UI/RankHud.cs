using UnityEngine;
using UnityEngine.UI;
using BlackSmith.Crafting;
using BlackSmith.Data;
using BlackSmith.Items;
using BlackSmith.Rank;

namespace BlackSmith.UI
{
    /// <summary>
    /// 대장장이 등급 HUD. 평소에는 작은 명패에 등급만 보여 주고, 누르면 아래의 넓은 명패에 다음 등급까지의 진행도나 승급 퀘스트를 펼친다.
    /// 펼친 명패는 명패를 다시 누르거나 HUD 버튼을 누르거나 제작이 시작되면 닫힌다. 튜토리얼 중에는 둘 다 숨긴다(견습은 튜토리얼 클리어가 조건).
    /// 필요 개수가 미정(-1)이면 '-'로 보인다.
    /// </summary>
    public class RankHud : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private RankController controller;
        [Tooltip("글자 뒤의 명패 오브젝트. 글자를 숨길 때 함께 숨긴다. 비워 두면 숨기지 않는다.")]
        [SerializeField] private GameObject plaque;
        [Tooltip("작은 명패의 버튼. 누르면 상세를 펼치거나 닫는다.")]
        [SerializeField] private Button toggleButton;
        [Tooltip("펼쳐지는 넓은 명패. 씬에서는 꺼 둔다.")]
        [SerializeField] private GameObject detailRoot;
        [SerializeField] private Text detailLabel;
        [Tooltip("펼친 명패의 버튼. 누르면 닫는다.")]
        [SerializeField] private Button detailButton;
        [Tooltip("누르면 상세를 닫는 버튼들(HUD의 도감·저장·상점·설정).")]
        [SerializeField] private Button[] closeButtons;
        [Tooltip("제작이 시작되면 상세를 닫는다.")]
        [SerializeField] private CraftingController crafting;

        private BlacksmithRankSettings settings;
        private bool lastTutorialPending;
        private string rankName = string.Empty;

        public bool IsExpanded => detailRoot != null && detailRoot.activeSelf;

        private void Awake()
        {
            UIFonts.Apply(label);
            UIFonts.Apply(detailLabel);
            if (toggleButton != null) toggleButton.onClick.AddListener(Toggle);
            if (detailButton != null) detailButton.onClick.AddListener(Collapse);
            if (closeButtons != null)
            {
                foreach (Button button in closeButtons)
                {
                    if (button != null) button.onClick.AddListener(Collapse);
                }
            }
            if (crafting != null) crafting.CraftStarted += Collapse;
            Collapse();
        }

        private void OnDestroy()
        {
            if (toggleButton != null) toggleButton.onClick.RemoveListener(Toggle);
            if (detailButton != null) detailButton.onClick.RemoveListener(Collapse);
            if (closeButtons != null)
            {
                foreach (Button button in closeButtons)
                {
                    if (button != null) button.onClick.RemoveListener(Collapse);
                }
            }
            if (crafting != null) crafting.CraftStarted -= Collapse;
        }

        public void Toggle() => SetExpanded(!IsExpanded);

        public void Collapse() => SetExpanded(false);

        private void SetExpanded(bool expanded)
        {
            if (detailRoot != null) detailRoot.SetActive(expanded && !lastTutorialPending);
            ShowRank();
        }

        private void ShowRank()
        {
            if (label != null) label.text = $"대장장이 등급\n<size=48>{rankName} {(IsExpanded ? "▲" : "▼")}</size>";
        }

        private void OnEnable()
        {
            if (controller != null) controller.Changed += Refresh;
        }

        private void Start()
        {
            settings = BlacksmithRankSettings.Load();
            Refresh();
        }

        private void OnDisable()
        {
            if (controller != null) controller.Changed -= Refresh;
        }

        private void Update()
        {
            // 튜토리얼이 끝나는 순간(판매 직후)에는 별도 이벤트가 없어 상태 변화만 살핀다.
            PlayerData player = GameSession.Current;
            bool pending = player != null && player.IsTutorialPending;
            if (pending != lastTutorialPending) Refresh();
        }

        private void Refresh()
        {
            if (label == null) return;

            PlayerData player = GameSession.Current;
            lastTutorialPending = player != null && player.IsTutorialPending;
            bool visible = player != null && !lastTutorialPending;
            label.enabled = visible;
            if (plaque != null) plaque.SetActive(visible);
            if (!visible)
            {
                Collapse();
                return;
            }

            rankName = settings != null ? settings.GetName(player.Rank) : player.Rank.ToString();
            string line2 = "최고 등급";
            if (controller != null)
            {
                RankProgress progress = controller.GetProgress();
                string progressLine = progress.HasNext
                    ? $"도감 {progress.Codex}/{Format(progress.RequiredCodex)} · master {progress.Masters}/{Format(progress.RequiredMasters)}"
                    : string.Empty;
                RankQuestSettings.QuestEntry quest;
                controller.TryGetActiveQuest(out quest);
                line2 = DescribeQuest(controller.GetQuestState(), quest, progressLine);
            }
            // 퀘스트 설명은 넓은 명패에서 제목과 내용을 두 줄로 나눠 보여 준다.
            if (detailLabel != null) detailLabel.text = line2.Replace("승급 퀘스트: ", "승급 퀘스트\n");
            ShowRank();
        }

        /// <summary>
        /// 펼친 명패의 문구. 조건 미달이면 진행도, 퀘스트 진행 중이면 퀘스트 설명, 조건은 채웠는데 퀘스트가 비어 있으면 준비 중, 최고 등급이면 최고 등급.
        /// 설명이 비어 있으면 레시피 id와 품질로 임시 표기한다. 문구는 임시이며 미정이다.
        /// </summary>
        public static string DescribeQuest(RankQuestState state, RankQuestSettings.QuestEntry quest, string progressLine)
        {
            switch (state)
            {
                case RankQuestState.Locked: return progressLine;
                case RankQuestState.Preparing: return "승급 퀘스트 준비 중";
                case RankQuestState.Active:
                    if (quest == null) return "승급 퀘스트 준비 중";
                    return !string.IsNullOrEmpty(quest.description)
                        ? $"승급 퀘스트: {quest.description}"
                        : $"승급 퀘스트: {quest.recipeId} {ItemQualityInfo.DisplayName(quest.minQuality)} 이상";
                default: return "최고 등급";
            }
        }

        private static string Format(int required) => required >= 0 ? required.ToString() : "-";
    }
}
