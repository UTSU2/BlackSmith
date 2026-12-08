using UnityEngine;
using UnityEngine.UI;
using BlackSmith.Crafting;
using BlackSmith.Data;
using BlackSmith.Tutorial;

namespace BlackSmith.UI
{
    /// <summary>
    /// 앱 종료 확인 창(Title·Game 공용). 상황에 맞는 안내를 보여 주고 종료 버튼을 눌러야 끈다.
    /// 오브젝트는 씬에서 활성으로 두고 content만 켜고 끈다.
    /// </summary>
    public class QuitConfirmPopup : MonoBehaviour
    {
        [Tooltip("어두운 막 + 상자. 씬에서는 꺼 둔다.")]
        [SerializeField] private GameObject content;
        [SerializeField] private Text messageLabel;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button cancelButton;

        [Header("진행 경고 (Game 씬에서만 켠다. 타이틀에서는 이전 세션 값이 남아 있어도 경고하지 않는다)")]
        [SerializeField] private bool warnAboutProgress;
        [SerializeField] private CraftingController crafting;
        [SerializeField] private TutorialController tutorial;

        [Header("문구")]
        [SerializeField] private string defaultMessage = "[임시] 게임을 종료할까요?";
        [SerializeField] private string tutorialMessage = "[임시] 처음부터 다시 시작합니다";
        [SerializeField] private string unsavedMessage = "[임시] 저장하지 않은 진행은 사라집니다";

        public bool IsOpen => content != null && content.activeSelf;

        private void Awake()
        {
            UIFonts.ApplyAll(this);
            if (content != null) content.SetActive(false);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
        }

        private void OnDestroy()
        {
            if (quitButton != null) quitButton.onClick.RemoveListener(Quit);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
        }

        public void Show()
        {
            if (messageLabel != null) messageLabel.text = GetMessage();
            if (content != null) content.SetActive(true);
        }

        public void Cancel()
        {
            if (content != null) content.SetActive(false);
        }

        /// <summary>현재 상황의 안내 문구.</summary>
        public string GetMessage()
        {
            if (!warnAboutProgress) return defaultMessage;
            if (tutorial != null && tutorial.IsActive) return tutorialMessage;
            bool crafted = crafting != null && crafting.IsCrafting;
            return crafted || GameSession.Current.HasUnsavedChanges ? unsavedMessage : defaultMessage;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
