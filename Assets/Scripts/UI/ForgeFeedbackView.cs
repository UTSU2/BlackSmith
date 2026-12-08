using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlackSmith.Crafting;

namespace BlackSmith.UI
{
    /// <summary>
    /// 단조 타격 연출: 판정 글자, 콤보 수, 주괴 그림 흔들림. 판정은 하지 않고, 시간은 ForgeMinigameView가 넘긴다.
    /// 입력 영역과 원은 움직이지 않는다.
    /// </summary>
    public class ForgeFeedbackView : MonoBehaviour
    {
        [Tooltip("판정 글자의 원본. 비활성 상태로 두고 playArea의 자식(앵커 가운데)으로 한다.")]
        [SerializeField] private Text judgementTemplate;
        [SerializeField] private Text comboLabel;
        [Tooltip("타격 때 흔들 주괴 그림.")]
        [SerializeField] private RectTransform shakeTarget;

        [SerializeField] private Color perfectColor = new Color(0.4f, 1f, 0.4f, 1f);
        [SerializeField] private Color goodColor = new Color(1f, 0.9f, 0.3f, 1f);
        [SerializeField] private Color missColor = new Color(1f, 0.3f, 0.3f, 1f);
        [Tooltip("판정 글자를 원 중심에서 올리는 높이(px).")]
        [SerializeField] private float judgementRise = 130f;
        [SerializeField] private float judgementTime = 0.35f;
        [SerializeField] private float shakeDistance = 8f;
        [SerializeField] private float shakeTime = 0.08f;

        private class Popup
        {
            public Text Text;
            public float Age;
        }

        private readonly List<Popup> popups = new List<Popup>();
        private float shakeElapsed = -1f;
        private Vector2 shakeBase;

        public void Report(ForgeMinigame.Circle circle, int combo, Vector2 anchoredPosition)
        {
            bool miss = circle.State == ForgeMinigame.CircleState.Miss;
            bool perfect = circle.State == ForgeMinigame.CircleState.Perfect;

            if (judgementTemplate != null)
            {
                Text text = Instantiate(judgementTemplate, judgementTemplate.transform.parent);
                text.text = miss ? "Miss" : perfect ? "Perfect" : "Good";
                text.color = miss ? missColor : perfect ? perfectColor : goodColor;
                text.raycastTarget = false;
                UIFonts.Apply(text);
                text.rectTransform.anchoredPosition = anchoredPosition + new Vector2(0f, judgementRise);
                text.transform.SetAsLastSibling();
                text.gameObject.SetActive(true);
                popups.Add(new Popup { Text = text });
            }

            if (comboLabel != null)
            {
                comboLabel.gameObject.SetActive(combo >= 2);
                comboLabel.text = combo + " COMBO";
                comboLabel.transform.SetAsLastSibling();
            }

            if (!miss && shakeTarget != null)
            {
                if (shakeElapsed < 0f) shakeBase = shakeTarget.anchoredPosition;
                shakeElapsed = 0f;
            }
        }

        public void Tick(float deltaTime)
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].Age += deltaTime;
                if (popups[i].Age >= judgementTime) Remove(i);
            }

            if (shakeElapsed < 0f) return;
            shakeElapsed += deltaTime;
            if (shakeElapsed >= shakeTime)
            {
                StopShake();
                return;
            }
            // 감쇠하는 흔들림. 가로·세로 주기를 다르게 해 한 방향으로만 흔들리지 않게 한다.
            float strength = shakeDistance * (1f - shakeElapsed / shakeTime);
            shakeTarget.anchoredPosition = shakeBase + new Vector2(
                Mathf.Sin(shakeElapsed * 190f), Mathf.Cos(shakeElapsed * 150f)) * strength;
        }

        public void Clear()
        {
            for (int i = popups.Count - 1; i >= 0; i--) Remove(i);
            if (comboLabel != null) comboLabel.gameObject.SetActive(false);
            StopShake();
        }

        private void Remove(int index)
        {
            Text text = popups[index].Text;
            popups.RemoveAt(index);
            if (text == null) return;
            text.gameObject.SetActive(false);
            Destroy(text.gameObject);
        }

        private void StopShake()
        {
            if (shakeElapsed >= 0f && shakeTarget != null) shakeTarget.anchoredPosition = shakeBase;
            shakeElapsed = -1f;
        }
    }
}
