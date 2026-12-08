using UnityEngine;
using UnityEngine.UI;
using BlackSmith.Crafting;

namespace BlackSmith.UI
{
    /// <summary>
    /// 제작 일시정지 창. 앱이 백그라운드로 가거나 포커스를 잃으면 제작을 멈추고, 계속하기 버튼으로만 재개한다.
    /// 상태는 CraftingController가 갖고 이 클래스는 표시와 입력 전달만 한다.
    /// 오브젝트는 씬에서 활성으로 두고(앱 중단 알림을 받아야 한다) content만 켜고 끈다.
    /// </summary>
    public class PausePopup : MonoBehaviour
    {
        [SerializeField] private CraftingController crafting;
        [Tooltip("어두운 막 + 상자. 씬에서는 꺼 둔다.")]
        [SerializeField] private GameObject content;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private QuitConfirmPopup quitPopup;

        public bool IsOpen => content != null && content.activeSelf;

        private void Awake()
        {
            UIFonts.ApplyAll(this);
            if (content != null) content.SetActive(false);
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResume);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
            if (crafting != null) crafting.PauseChanged += OnPauseChanged;
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResume);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
            if (crafting != null) crafting.PauseChanged -= OnPauseChanged;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && crafting != null) crafting.Pause();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && crafting != null) crafting.Pause();
        }

        private void OnResume()
        {
            if (crafting != null) crafting.Resume();
        }

        private void OnQuit()
        {
            if (quitPopup != null) quitPopup.Show();
        }

        private void OnPauseChanged(bool paused)
        {
            if (content != null) content.SetActive(paused);
        }
    }
}
