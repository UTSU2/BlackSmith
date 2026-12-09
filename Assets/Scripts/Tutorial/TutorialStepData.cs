using UnityEngine;

namespace BlackSmith.Tutorial
{
    /// <summary>튜토리얼 한 단계의 정적 데이터.</summary>
    [CreateAssetMenu(fileName = "TutorialStep", menuName = "BlackSmith/Tutorial Step")]
    public class TutorialStepData : ScriptableObject
    {
        [SerializeField, TextArea] private string message;
        [SerializeField] private TutorialCondition condition;
        [SerializeField] private string itemId;
        [Tooltip("팝업이 뜨는 위치. 상점 안에서 진행하는 단계는 위쪽 탭 버튼을 가리지 않게 하단으로 둔다.")]
        [SerializeField] private TutorialPopupPosition popupPosition;
        [Tooltip("이 단계에서 깜빡이는 테두리로 강조할 대상. 아이콘만 있는 버튼이 무엇인지 알려 주는 용도.")]
        [SerializeField] private TutorialHighlightTarget highlight;

        /// <summary>빈 문자열이면 팝업을 숨긴다.</summary>
        public string Message => message;
        public TutorialPopupPosition PopupPosition => popupPosition;
        public TutorialHighlightTarget Highlight => highlight;
        public TutorialCondition Condition => condition;
        /// <summary>HaveItem / ItemGone 조건에서 쓰는 아이템 ID.</summary>
        public string ItemId => itemId;
    }
}
