using UnityEngine;

namespace BlackSmith.UI
{
    /// <summary>
    /// 세로 화면에서 월드(배경·소품)가 항상 가로 10.8단위(1080px, PPU 100) 이상 보이도록 카메라 크기를 맞춘다.
    /// UI 캔버스의 Expand 방식(기준 1080×1920)과 같은 비율로 커진다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PortraitCameraFitter : MonoBehaviour
    {
        private const float HalfWidth = 5.4f;
        private const float MinSize = 9.6f;

        private Camera target;

        private void Awake()
        {
            target = GetComponent<Camera>();
            Apply();
        }

        private void Update() => Apply();

        private void Apply()
        {
            float size = CalculateSize(target.aspect);
            if (!Mathf.Approximately(target.orthographicSize, size)) target.orthographicSize = size;
        }

        /// <summary>화면 비율(가로/세로)에 맞는 orthographic size.</summary>
        public static float CalculateSize(float aspect)
        {
            return aspect > 0f ? Mathf.Max(MinSize, HalfWidth / aspect) : MinSize;
        }
    }
}
