using UnityEngine;

namespace BlackSmith.UI
{
    /// <summary>
    /// RectTransform을 화면의 안전 영역(노치·홈 표시줄을 뺀 영역)에 맞춘다.
    /// 캔버스 바로 아래의 전체 화면 컨테이너에 붙이고, 조작 UI를 그 자식으로 둔다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect appliedArea;
        private Vector2 appliedScreen;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != appliedArea || Screen.width != appliedScreen.x || Screen.height != appliedScreen.y) Apply();
        }

        private void Apply()
        {
            appliedArea = Screen.safeArea;
            appliedScreen = new Vector2(Screen.width, Screen.height);

            RectTransform rect = (RectTransform)transform;
            ToAnchors(appliedArea, appliedScreen, out Vector2 min, out Vector2 max);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>안전 영역(px)을 화면 대비 앵커(0~1)로 바꾼다. 화면 크기가 0이면 전체 화면으로 본다.</summary>
        public static void ToAnchors(Rect safeArea, Vector2 screenSize, out Vector2 min, out Vector2 max)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f)
            {
                min = Vector2.zero;
                max = Vector2.one;
                return;
            }

            min = new Vector2(safeArea.xMin / screenSize.x, safeArea.yMin / screenSize.y);
            max = new Vector2(safeArea.xMax / screenSize.x, safeArea.yMax / screenSize.y);
        }
    }
}
