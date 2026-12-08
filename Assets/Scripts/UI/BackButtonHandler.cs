using UnityEngine;
using UnityEngine.InputSystem;
using BlackSmith.Crafting;

namespace BlackSmith.UI
{
    /// <summary>
    /// Android 뒤로 가기(Input System의 escape). 씬마다 하나를 두고, 누를 때마다 아래 순서에서 처음 해당하는 것 하나만 처리한다.
    /// 창은 각 창의 닫기 메서드로 닫는다. 새 창을 만들면 여기에 등록한다. 연결하지 않은 항목은 건너뛴다.
    /// 튜토리얼 안내는 창으로 세지 않는다.
    /// </summary>
    public class BackButtonHandler : MonoBehaviour
    {
        [SerializeField] private QuitConfirmPopup quitPopup;

        [Header("제작 (Game 씬)")]
        [SerializeField] private CraftingController crafting;
        [SerializeField] private CraftResultPopup resultPopup;
        [SerializeField] private RankPromotionPopup promotionPopup;

        [Header("창")]
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private SaveLoadPanel saveLoadPanel;
        [SerializeField] private ShopPanel shopPanel;
        [SerializeField] private ShopBuyPopup buyPopup;
        [SerializeField] private CodexPanel codexPanel;
        [SerializeField] private CraftingPanel craftingPanel;
        [SerializeField] private SkipGearPopup skipGearPopup;
        [SerializeField] private RankHud rankHud;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HandleBack();
        }

        public void HandleBack()
        {
            if (quitPopup != null && quitPopup.IsOpen) { quitPopup.Cancel(); return; }
            if (crafting != null && crafting.IsCrafting)
            {
                // 이미 정지 상태면 Pause가 무시하므로, 뒤로 가기로는 재개되지 않는다.
                crafting.Pause();
                return;
            }
            // 결과·승급 팝업은 확인 버튼으로만 닫는다.
            if (resultPopup != null && resultPopup.IsOpen) return;
            if (promotionPopup != null && promotionPopup.IsOpen) return;
            // 연출 중에 닫으면 연출은 무시되고 패널의 정리만 실행되므로 아무것도 하지 않는다.
            if (IsTransitionPlaying()) return;
            if (CloseTopWindow()) return;
            if (quitPopup != null) quitPopup.Show();
        }

        private bool IsTransitionPlaying()
        {
            return (settingsPanel != null && settingsPanel.IsTransitionPlaying)
                || (saveLoadPanel != null && saveLoadPanel.IsTransitionPlaying)
                || (shopPanel != null && shopPanel.IsTransitionPlaying)
                || (codexPanel != null && codexPanel.IsTransitionPlaying);
        }

        private bool CloseTopWindow()
        {
            // 확인 창과 작은 팝업이 패널보다 먼저다. 부모 패널이 닫혀 있으면 켜진 채 남은 자식은 무시한다.
            if (saveLoadPanel != null && saveLoadPanel.IsOpen && saveLoadPanel.IsConfirmOpen) { saveLoadPanel.OnCancelOverwrite(); return true; }
            if (settingsPanel != null && settingsPanel.IsOpen && settingsPanel.IsConfirmOpen) { settingsPanel.CloseConfirm(); return true; }
            if (buyPopup != null && buyPopup.gameObject.activeInHierarchy) { buyPopup.Close(); return true; }

            if (settingsPanel != null && settingsPanel.IsOpen) { settingsPanel.Close(); return true; }
            if (saveLoadPanel != null && saveLoadPanel.IsOpen) { saveLoadPanel.Close(); return true; }
            if (shopPanel != null && shopPanel.IsOpen) { shopPanel.Close(); return true; }
            if (codexPanel != null && codexPanel.IsOpen) { codexPanel.Close(); return true; }
            if (craftingPanel != null && craftingPanel.IsOpen) { craftingPanel.Close(); return true; }
            if (skipGearPopup != null && skipGearPopup.IsOpen) { skipGearPopup.Close(); return true; }
            if (rankHud != null && rankHud.IsExpanded) { rankHud.Collapse(); return true; }
            return false;
        }
    }
}
