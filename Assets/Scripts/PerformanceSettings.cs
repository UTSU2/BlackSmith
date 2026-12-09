using UnityEngine;

namespace BlackSmith
{
    /// <summary>
    /// 실행 시 한 번 적용하는 성능 설정. 안드로이드는 목표 프레임을 정하지 않으면 30fps로 도는 기기가 많다.
    /// </summary>
    public static class PerformanceSettings
    {
        public const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            // vSync가 켜져 있으면 목표 프레임 값이 무시되는 플랫폼이 있어 함께 끈다.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
