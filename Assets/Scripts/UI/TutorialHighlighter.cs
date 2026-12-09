using UnityEngine;
using UnityEngine.UI;
using BlackSmith.Tutorial;

namespace BlackSmith.UI
{
    /// <summary>
    /// 튜토리얼 중 아이콘만 있는 버튼(상점·도감)과 월드의 모루를 깜빡이는 원형 테두리로 강조한다.
    /// 무엇을 언제 강조할지는 TutorialController가 정한다. 입력을 막지 않는다(레이캐스트 대상 아님).
    /// 대상과 관련된 패널(상점·제작·도감 등)이 열려 있는 동안에는 테두리를 숨긴다.
    /// </summary>
    public class TutorialHighlighter : MonoBehaviour
    {
        [Tooltip("테두리 그림. 흰색에 가까운 링 그림을 색으로 물들인다.")]
        [SerializeField] private Image ring;
        [SerializeField] private RectTransform shopButton;
        [SerializeField] private RectTransform codexButton;
        [Tooltip("모루의 Collider2D. 월드 좌표를 화면 좌표로 바꿔 테두리를 놓는다.")]
        [SerializeField] private Collider2D anvil;
        [Tooltip("모루를 화면 좌표로 바꿀 월드 카메라. 비우면 Camera.main.")]
        [SerializeField] private Camera worldCamera;
        [Tooltip("이 중 하나라도 열려 있으면 테두리를 숨긴다.")]
        [SerializeField] private GameObject[] hideWhenOpen;
        [Header("모양")]
        [SerializeField] private Color color = new Color(1f, 0.82f, 0.25f, 1f);
        [Tooltip("버튼 크기에 곱해 테두리 지름을 정한다.")]
        [SerializeField] private float buttonPadding = 1.5f;
        [Tooltip("모루 화면 크기에 곱해 테두리 지름을 정한다.")]
        [SerializeField] private float anvilPadding = 1.05f;
        [Min(0.1f)] [SerializeField] private float period = 0.9f;
        [Range(0f, 0.5f)] [SerializeField] private float scaleSwing = 0.1f;
        [Range(0f, 1f)] [SerializeField] private float minAlpha = 0.55f;

        private TutorialHighlightTarget target;
        private float time;

        private void Awake()
        {
            if (ring != null) ring.raycastTarget = false;
            Apply();
        }

        /// <summary>대상을 강조한다. None이면 숨긴다.</summary>
        public void Show(TutorialHighlightTarget newTarget)
        {
            target = newTarget;
            time = 0f;
            Apply();
        }

        public void Hide()
        {
            Show(TutorialHighlightTarget.None);
        }

        private void LateUpdate()
        {
            if (target == TutorialHighlightTarget.None) return;
            Apply();
        }

        private void Apply()
        {
            if (ring == null) return;
            if (target == TutorialHighlightTarget.None || IsAnyPanelOpen() || !TryPlace())
            {
                ring.gameObject.SetActive(false);
                return;
            }

            time += Time.unscaledDeltaTime;
            float pulse = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * time / period);
            ring.rectTransform.localScale = Vector3.one * (1f + scaleSwing * pulse);
            Color c = color;
            c.a = Mathf.Lerp(1f, minAlpha, pulse);
            ring.color = c;
            ring.gameObject.SetActive(true);
        }

        private bool IsAnyPanelOpen()
        {
            if (hideWhenOpen == null) return false;
            foreach (GameObject panel in hideWhenOpen)
            {
                if (panel != null && panel.activeInHierarchy) return true;
            }
            return false;
        }

        // 대상의 화면 위치와 크기를 테두리의 부모 좌표로 바꿔 놓는다. 놓을 수 없으면 false.
        private bool TryPlace()
        {
            RectTransform parent = ring.rectTransform.parent as RectTransform;
            Canvas canvas = ring.canvas;
            if (parent == null || canvas == null) return false;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            Vector2 centerScreen;
            float diameter;
            if (target == TutorialHighlightTarget.Anvil)
            {
                Camera cam = worldCamera != null ? worldCamera : Camera.main;
                if (anvil == null || cam == null) return false;
                Bounds bounds = anvil.bounds;
                Vector2 min = cam.WorldToScreenPoint(bounds.min);
                Vector2 max = cam.WorldToScreenPoint(bounds.max);
                centerScreen = (min + max) * 0.5f;
                if (!ScreenToParent(parent, uiCamera, min, out Vector2 localMin)
                    || !ScreenToParent(parent, uiCamera, max, out Vector2 localMax)) return false;
                Vector2 size = localMax - localMin;
                diameter = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y)) * anvilPadding;
            }
            else
            {
                RectTransform button = target == TutorialHighlightTarget.Shop ? shopButton : codexButton;
                if (button == null || !button.gameObject.activeInHierarchy) return false;
                // position은 피벗 위치이므로 rect의 가운데를 월드 좌표로 바꿔 쓴다.
                centerScreen = RectTransformUtility.WorldToScreenPoint(uiCamera, button.TransformPoint(button.rect.center));
                // 버튼 크기를 부모 좌표 크기로 바꾼다(캔버스 배율을 거치므로 월드 크기 비율로 환산).
                float ratio = button.lossyScale.x / parent.lossyScale.x;
                diameter = Mathf.Max(button.rect.width, button.rect.height) * ratio * buttonPadding;
            }

            if (!ScreenToParent(parent, uiCamera, centerScreen, out Vector2 center)) return false;
            // 테두리는 부모의 가운데 앵커/피벗 기준으로 놓는다.
            RectTransform rt = ring.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center - Vector2.Scale(parent.rect.size, parent.pivot - new Vector2(0.5f, 0.5f));
            rt.sizeDelta = Vector2.one * diameter;
            return true;
        }

        private static bool ScreenToParent(RectTransform parent, Camera uiCamera, Vector2 screen, out Vector2 local)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out local);
        }
    }
}
