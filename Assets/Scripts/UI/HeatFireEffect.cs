using UnityEngine;
using UnityEngine.UI;

namespace BlackSmith.UI
{
    /// <summary>
    /// 가열 화면의 불길. 바 값이 목표 구간보다 낮으면 작게, 구간 안이면 적당하게, 위면 과하게 타오른다.
    /// 연출만 하며 판정에는 관여하지 않는다. 불꽃 Image는 아래쪽 pivot이어야 한다.
    /// </summary>
    public class HeatFireEffect : MonoBehaviour
    {
        [SerializeField] private Image[] flames;
        [Tooltip("불 세기에 따라 밝기가 변할 화덕 그림. 비워 두면 바꾸지 않는다.")]
        [SerializeField] private Image furnace;

        [Header("세기 (1 = 적당한 불)")]
        [SerializeField] private float weakest = 0.2f;
        [SerializeField] private float weak = 0.6f;
        [SerializeField] private float strong = 1.6f;
        [SerializeField] private float strongest = 2.2f;
        [Tooltip("구간에서 이만큼(바 대비) 벗어나면 가장 약하거나 강하다.")]
        [SerializeField, Min(0.01f)] private float fullDistance = 0.35f;
        [Tooltip("세기가 변하는 속도(초당).")]
        [SerializeField, Min(0.1f)] private float changeSpeed = 6f;

        [Header("모양")]
        [SerializeField, Range(0f, 0.5f)] private float flicker = 0.12f;
        [SerializeField] private Color weakColor = new Color(0.85f, 0.4f, 0.3f, 1f);
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color strongColor = new Color(1f, 0.95f, 0.75f, 1f);

        private float level = 1f;
        private float target = 1f;

        public void SetHeat(float value, float center, float halfWidth)
        {
            float below = center - halfWidth - value;
            float above = value - center - halfWidth;
            if (below > 0f) target = Mathf.Lerp(weak, weakest, below / fullDistance);
            else if (above > 0f) target = Mathf.Lerp(strong, strongest, above / fullDistance);
            else target = 1f;
        }

        private void OnEnable()
        {
            level = target = 1f;
        }

        private void Update()
        {
            level = Mathf.MoveTowards(level, target, changeSpeed * Time.deltaTime);
            float low = Mathf.InverseLerp(weakest, 1f, level);
            float high = Mathf.InverseLerp(1f, strongest, level);
            Color color = level < 1f ? Color.Lerp(weakColor, normalColor, low) : Color.Lerp(normalColor, strongColor, high);

            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null) continue;
                // 겹친 불꽃이 따로 흔들리도록 서로 다른 박자를 쓴다. 셀수록 거칠게 흔들린다.
                float noise = Mathf.PerlinNoise(Time.time * (5f + i * 2f) * Mathf.Max(0.6f, level), i * 7.3f) - 0.5f;
                float width = Mathf.Lerp(0.6f, 1f, low) + high * 0.15f;
                float height = level * (1f + noise * flicker * 2f * (1f + high));
                flames[i].rectTransform.localScale = new Vector3(width * (i % 2 == 0 ? 1f : -1f), height, 1f);
                flames[i].color = color;
            }

            if (furnace != null)
            {
                float brightness = level < 1f ? Mathf.Lerp(0.55f, 0.8f, low) : Mathf.Lerp(0.8f, 1f, high);
                furnace.color = new Color(brightness, brightness, brightness, 1f);
            }
        }
    }
}
