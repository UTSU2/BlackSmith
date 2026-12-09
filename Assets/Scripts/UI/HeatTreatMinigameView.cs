using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using BlackSmith.Crafting;

namespace BlackSmith.UI
{
    /// <summary>
    /// 열처리(담금질) 화면. 칼날 색, 물에 담기는 움직임, 김을 그리고 위아래 스와이프를 전달한다. 판정은 하지 않는다.
    /// 이 오브젝트(PlayArea)가 입력을 받으므로 Image(raycastTarget)가 있어야 한다.
    /// </summary>
    public class HeatTreatMinigameView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int PuffCount = 14;
        private const float PuffLife = 0.9f;

        [Header("구성")]
        [Tooltip("담그는 칼날.")]
        [SerializeField] private Image blade;
        [Tooltip("김이 생기는 곳(수면). 물보다 위에 그려지는 자식이어야 한다.")]
        [SerializeField] private RectTransform steamOrigin;
        [Tooltip("지금 밀 방향과 판정 결과. 비워 두면 표시하지 않는다.")]
        [SerializeField] private Text progressLabel;
        [Tooltip("Show/Hide로 켜고 끌 오브젝트(배경 포함 패널). 비워 두면 이 오브젝트를 쓴다.")]
        [SerializeField] private GameObject panelRoot;

        [Header("칼날")]
        [SerializeField] private float raisedY = 250f;
        [SerializeField] private float plungedY = -230f;
        [SerializeField, Min(1f)] private float moveSpeed = 3000f;
        [Tooltip("달궈지는 색. 왼쪽부터 시작, 가운데가 담그기 알맞은 색, 오른쪽이 과열이다.")]
        [SerializeField] private Color darkColor = new Color(0.4f, 0.1f, 0.08f, 1f);
        [SerializeField] private Color idealColor = new Color(1f, 0.48f, 0.05f, 1f);
        [SerializeField] private Color overColor = new Color(1f, 0.97f, 0.82f, 1f);
        [SerializeField] private Color cooledColor = new Color(0.75f, 0.8f, 0.86f, 1f);

        [Header("김")]
        [SerializeField] private float puffSize = 220f;
        [SerializeField] private float puffRise = 420f;
        [SerializeField] private float puffSpread = 260f;

        [Header("정답 번쩍")]
        [Tooltip("담그기·꺼내기의 정답 순간(진행도 1)에 한 번 번쩍이는 빛의 크기.")]
        [SerializeField] private float flashSize = 520f;
        [Min(0.05f)] [SerializeField] private float flashDuration = 0.3f;
        [SerializeField] private Color flashColor = new Color(1f, 0.92f, 0.55f, 1f);

        [Header("입력")]
        [Tooltip("스와이프로 인정하는 세로 거리(화면 높이 대비).")]
        [SerializeField, Range(0.01f, 0.5f)] private float swipeThreshold = 0.05f;

        private readonly Image[] puffs = new Image[PuffCount];
        private readonly float[] puffAge = new float[PuffCount];
        private readonly float[] puffStrength = new float[PuffCount];
        private Image flash;
        private float flashAge;
        // 정답 순간에 이미 번쩍인 단계. 한 단계에 한 번만 번쩍인다.
        private QuenchPhase? flashedPhase;
        private HeatTreatMinigame game;
        private Texture2D puffTexture;
        private Sprite puffSprite;
        private string results = "";
        private float spawnTimer;
        private bool paused;
        // 먼저 댄 손가락만 처리하고, 한 번 대서 한 번만 민 것으로 친다.
        private int? activePointer;
        private float pressY;
        private bool swiped;

        private GameObject Root => panelRoot != null ? panelRoot : gameObject;

        private void Awake()
        {
            UIFonts.ApplyAll(this);
        }

        private void OnDestroy()
        {
            if (puffSprite != null) Destroy(puffSprite);
            if (puffTexture != null) Destroy(puffTexture);
        }

        /// <summary>미니게임을 보여주기 시작한다. 게임 시작(Begin)은 호출한 쪽이 한다.</summary>
        public void Show(HeatTreatMinigame heatTreat)
        {
            Unsubscribe();
            game = heatTreat;
            game.Judged += OnJudged;
            results = "";
            spawnTimer = 0f;
            activePointer = null;
            flashedPhase = null;
            flashAge = flashDuration;
            Root.SetActive(true);
            CreatePuffs();
            ClearPuffs();
            if (blade != null) SetBladeY(raisedY);
            Draw(0f);
        }

        public void Hide()
        {
            Unsubscribe();
            game = null;
            activePointer = null;
            Root.SetActive(false);
        }

        /// <summary>일시정지 중에는 입력을 받지 않는다.</summary>
        public void SetPaused(bool value)
        {
            paused = value;
            if (value) activePointer = null;
        }

        private void Unsubscribe()
        {
            if (game != null) game.Judged -= OnJudged;
        }

        private void OnJudged(float score)
        {
            results += score >= 1f ? " ●" : score > 0f ? " ◐" : " ×";
        }

        private void Update()
        {
            if (game == null) return;
            Draw(paused ? 0f : UnityEngine.Time.deltaTime);
        }

        private void Draw(float deltaTime)
        {
            bool submerged = game.Phase == QuenchPhase.Cooling;
            if (blade != null)
            {
                float targetY = submerged ? plungedY : raisedY;
                SetBladeY(Mathf.MoveTowards(blade.rectTransform.anchoredPosition.y, targetY, moveSpeed * deltaTime));
                if (game.Phase == QuenchPhase.Heating) blade.color = HeatColor(game.Progress);
                else if (submerged) blade.color = Color.Lerp(HeatColor(game.PlungedProgress), cooledColor, game.Progress);
                else blade.color = cooledColor;
            }

            DrawSteam(deltaTime);
            DrawFlash(deltaTime);

            if (progressLabel != null)
            {
                string arrow = game.Phase == QuenchPhase.Heating ? "↓" : submerged ? "↑" : "";
                progressLabel.text = (arrow + results).Trim();
            }
        }

        // 알맞은 순간(진행도 1)이 되면 담그기는 칼날 위에, 꺼내기는 수면 위에 빛이 한 번 번쩍인다.
        private void DrawFlash(float deltaTime)
        {
            if (flash == null) return;

            QuenchPhase phase = game.Phase;
            if ((phase == QuenchPhase.Heating || phase == QuenchPhase.Cooling) && flashedPhase != phase && game.Progress >= 1f)
            {
                flashedPhase = phase;
                flashAge = 0f;
                RectTransform source = phase == QuenchPhase.Heating && blade != null ? blade.rectTransform : steamOrigin;
                flash.rectTransform.anchoredPosition = source.anchoredPosition;
            }

            flashAge += deltaTime;
            float t = flashAge / flashDuration;
            flash.enabled = t < 1f;
            if (t >= 1f) return;

            flash.rectTransform.sizeDelta = Vector2.one * flashSize * Mathf.Lerp(0.5f, 1.4f, t);
            Color color = flashColor;
            color.a = flashColor.a * (1f - t) * (1f - t);
            flash.color = color;
        }

        private Color HeatColor(float progress)
        {
            return progress <= 1f
                ? Color.Lerp(darkColor, idealColor, progress)
                : Color.Lerp(idealColor, overColor, progress - 1f);
        }

        private void SetBladeY(float y)
        {
            RectTransform rect = blade.rectTransform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        // 담근 직후 가장 짙고, 알맞은 순간(진행도 1)에 거의 사라지며, 그 직후 완전히 없어진다.
        private float SteamStrength()
        {
            if (game.Phase != QuenchPhase.Cooling) return 0f;
            float p = game.Progress;
            return p <= 1f ? Mathf.Lerp(1f, 0.12f, p) : Mathf.Lerp(0.12f, 0f, (p - 1f) * 6f);
        }

        private void DrawSteam(float deltaTime)
        {
            if (steamOrigin == null) return;

            float strength = SteamStrength();
            spawnTimer -= deltaTime;
            if (strength > 0f && spawnTimer <= 0f)
            {
                spawnTimer = PuffLife / PuffCount;
                for (int i = 0; i < PuffCount; i++)
                {
                    if (puffAge[i] < PuffLife) continue;
                    puffAge[i] = 0f;
                    puffStrength[i] = strength;
                    puffs[i].rectTransform.anchoredPosition = new Vector2(Random.Range(-puffSpread, puffSpread) * strength, 0f);
                    break;
                }
            }

            for (int i = 0; i < PuffCount; i++)
            {
                if (puffs[i] == null) continue;
                puffAge[i] += deltaTime;
                float t = puffAge[i] / PuffLife;
                puffs[i].enabled = t < 1f;
                if (t >= 1f) continue;

                RectTransform rect = puffs[i].rectTransform;
                rect.anchoredPosition += new Vector2(0f, puffRise * deltaTime);
                rect.sizeDelta = Vector2.one * puffSize * Mathf.Lerp(0.5f, 1.3f, t) * Mathf.Lerp(0.4f, 1f, puffStrength[i]);
                // 새 김이 옅어지는 것이 바로 보이도록 남은 김도 지금 세기를 따라간다.
                float alpha = Mathf.Min(puffStrength[i], strength + 0.1f) * (1f - t);
                puffs[i].color = new Color(1f, 1f, 1f, alpha);
            }
        }

        private void CreatePuffs()
        {
            if (steamOrigin == null || puffs[0] != null) return;

            const int size = 64;
            puffTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                    puffTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, distance)));
                }
            }
            puffTexture.Apply();
            puffSprite = Sprite.Create(puffTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));

            GameObject flashObject = new GameObject("CorrectFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flashObject.layer = steamOrigin.gameObject.layer;
            flashObject.transform.SetParent(steamOrigin.parent, false);
            flashObject.transform.SetAsLastSibling();
            flash = flashObject.GetComponent<Image>();
            flash.sprite = puffSprite;
            flash.raycastTarget = false;
            flash.enabled = false;

            for (int i = 0; i < PuffCount; i++)
            {
                GameObject puff = new GameObject("Steam", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                puff.layer = steamOrigin.gameObject.layer;
                puff.transform.SetParent(steamOrigin, false);
                puffs[i] = puff.GetComponent<Image>();
                puffs[i].sprite = puffSprite;
                puffs[i].raycastTarget = false;
            }
        }

        private void ClearPuffs()
        {
            for (int i = 0; i < PuffCount; i++)
            {
                puffAge[i] = PuffLife;
                if (puffs[i] != null) puffs[i].enabled = false;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (paused || game == null || eventData.button != PointerEventData.InputButton.Left || activePointer.HasValue) return;
            activePointer = eventData.pointerId;
            pressY = eventData.position.y;
            swiped = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (paused || game == null || swiped || activePointer != eventData.pointerId) return;
            float delta = eventData.position.y - pressY;
            if (Mathf.Abs(delta) < Screen.height * swipeThreshold) return;
            swiped = true;
            game.HandleSwipe(delta > 0f ? 1 : -1);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (activePointer == eventData.pointerId) activePointer = null;
        }
    }
}
