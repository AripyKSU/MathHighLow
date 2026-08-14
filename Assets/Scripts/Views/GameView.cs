using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using MathHighLow.Models;
using MathHighLow.Services;

namespace MathHighLow.Views
{
    /// <summary>
    /// ✅ 수정: 연산자 버튼 완전 제거
    /// 
    /// Canvas에 부착되어 모든 UI 요소를 관리하고 이벤트를 구독/발행합니다.
    /// 이제 연산자는 카드로만 처리합니다!
    /// </summary>
    public class GameView : MonoBehaviour
    {
        [Header("프리팹")]
        [SerializeField] private CardView cardPrefab;

        [Header("UI 컨테이너 (손패)")]
        [SerializeField] private Transform playerHandContainer;
        [SerializeField] private Transform aiHandContainer;

        [Header("상태 텍스트")]
        [SerializeField] private TextMeshProUGUI playerHpText;
        [SerializeField] private TextMeshProUGUI aiHpText;
        [SerializeField] private TextMeshProUGUI playerExpressionText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("목표값 버튼")]
        [SerializeField] private List<Button> targetButtons;
        [SerializeField] private TextMeshProUGUI targetText;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color selectedColor = Color.blue;
        private int currentSelectedTarget = -1;

        [Header("기본 버튼")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button resetButton;

        [Header("결과 패널")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TextMeshProUGUI resultSummaryText;
        [SerializeField] private TextMeshProUGUI resultDetailText;
        
        [Header("HP Globe")]
        [SerializeField] private HealthSystem playerHealthSystem;
        [SerializeField] private HealthSystem aiHealthSystem;

        [Header("캐릭터 애니메이터")]
        [SerializeField] private Animator playerAnimator;
        [SerializeField] private Animator mobAnimator;
        [SerializeField] private RuntimeAnimatorController[] bossControllers;
        [SerializeField] private SpriteRenderer playerSpriteRenderer;
        [SerializeField] private SpriteRenderer mobSpriteRenderer;

        [Header("전투 효과음")]
        [SerializeField] private AudioSource attackAudioSource;
        [SerializeField] private AudioClip playerAttackSfx;
        [SerializeField] private AudioClip[] bossAttackSfx;

        private int currentBossIndex;

        private int playerMaxHp = 40;
        private int bossMaxHp = 10;
        private Coroutine resultDisplayCoroutine;

        // 생성된 카드 뷰 오브젝트들을 관리
        private List<GameObject> spawnedCards = new List<GameObject>();

        #region 이벤트 구독 (OnEnable / OnDisable)

        void OnEnable()
        {
            // 점수
            GameEvents.OnScoreChanged += UpdateScoreText;

            // 라운드 진행
            GameEvents.OnRoundStarted += HandleRoundStarted;
            GameEvents.OnCardAdded += HandleCardAdded;
            GameEvents.OnRoundEnded += HandleRoundEnded;
            GameEvents.OnStageStarted += HandleStageStarted;
            GameEvents.OnBossDefeated += HandleBossDefeated;
            GameEvents.OnPlayerDefeated += HandlePlayerDefeated;

            // 플레이어 입력
            GameEvents.OnExpressionUpdated += UpdateExpressionText;
            GameEvents.OnTimerUpdated += UpdateTimerText;
            GameEvents.OnTargetSelected += UpdateTargetText;

            // 제출 가능 여부
            GameEvents.OnSubmitAvailabilityChanged += UpdateSubmitAvailability;

            // ✅ 추가: 상태 텍스트
            GameEvents.OnStatusTextUpdated += UpdateStatusText;

            // 게임 종료
            GameEvents.OnGameOver += HandleGameOver;
        }

        void OnDisable()
        {
            GameEvents.OnScoreChanged -= UpdateScoreText;
            GameEvents.OnRoundStarted -= HandleRoundStarted;
            GameEvents.OnCardAdded -= HandleCardAdded;
            GameEvents.OnRoundEnded -= HandleRoundEnded;
            GameEvents.OnStageStarted -= HandleStageStarted;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
            GameEvents.OnPlayerDefeated -= HandlePlayerDefeated;
            GameEvents.OnExpressionUpdated -= UpdateExpressionText;
            GameEvents.OnTimerUpdated -= UpdateTimerText;
            GameEvents.OnTargetSelected -= UpdateTargetText;
            GameEvents.OnSubmitAvailabilityChanged -= UpdateSubmitAvailability;
            GameEvents.OnStatusTextUpdated -= UpdateStatusText; // ✅ 추가
            GameEvents.OnGameOver -= HandleGameOver;
        }

        #endregion

        #region 버튼 리스너 (Start)

        void Start()
        {
            // 기본 버튼
            submitButton.onClick.AddListener(() => GameEvents.InvokeSubmit());
            resetButton.onClick.AddListener(() => GameEvents.InvokeReset());

            // 목표값은 매 라운드 RoundController가 1~20 중 무작위로 정합니다.
            foreach (Button targetButton in targetButtons)
            {
                if (targetButton != null)
                    targetButton.gameObject.SetActive(false);
            }

            // 초기화
            resultPanel.SetActive(false);
            UpdateExpressionText("");
            UpdateTimerText(0, 60);
        }

        #endregion

        #region 입력 핸들러 (UI -> Event)

        private void SelectTarget(int buttonIndex, int targetValue)
        {
            // ✅ 수정: 바로 색상 변경
            currentSelectedTarget = targetValue;

            // 즉시 버튼 색상 업데이트
            for (int i = 0; i < targetButtons.Count; i++)
            {
                if (targetButtons[i] == null) continue;

                // 버튼에 연결된 목표값 확인 (0번=1, 1번=20)
                int buttonTargetValue = (i == 0) ? 1 : 20;

                // 선택된 버튼은 파란색, 나머지는 흰색
                ColorBlock colors = targetButtons[i].colors;
                colors.normalColor = (buttonTargetValue == targetValue) ? selectedColor : normalColor;
                targetButtons[i].colors = colors;
            }

            // 이벤트 발행 (다른 시스템에 알림)
            GameEvents.InvokeTargetSelected(targetValue);
        }

        #endregion

        #region 로직 핸들러 (Event -> UI)

        private void UpdateScoreText(int playerHp, int aiHp)
        {
            if (playerHealthSystem != null)
            {
                playerHealthSystem.SetHealth(
                    playerHp,
                    playerMaxHp
                );
            }

            if (aiHealthSystem != null)
            {
                aiHealthSystem.SetHealth(
                    aiHp,
                    bossMaxHp
                );
            }

            if (playerHpText != null)
            {
                playerHpText.text =
                    $"PLAYER CORE  {playerHp}/{playerMaxHp}";
            }

            if (aiHpText != null)
            {
                aiHpText.text =
                    $"BOSS CORE  {aiHp}/{bossMaxHp}";
            }
        }

        private void HandleStageStarted(StageConfig stage)
        {
            currentBossIndex = Mathf.Max(0, stage.StageNumber - 1);
            bossMaxHp = stage.BossHp;
            if (mobAnimator != null && bossControllers != null && stage.StageNumber <= bossControllers.Length)
            {
                RuntimeAnimatorController controller = bossControllers[stage.StageNumber - 1];
                if (controller != null)
                    mobAnimator.runtimeAnimatorController = controller;
            }

            if (mobSpriteRenderer != null)
            {
                mobSpriteRenderer.enabled = true;
                mobSpriteRenderer.color = Color.white;
            }

            GameEvents.InvokeStatusTextUpdated($"STAGE {stage.StageNumber} // {stage.BossName} 접속");
        }

        private void HandleBossDefeated()
        {
            HideResultPanel();
            if (mobAnimator != null) mobAnimator.SetTrigger("death");
            if (mobSpriteRenderer != null) StartCoroutine(BlinkAndHide(mobSpriteRenderer));
        }

        private void HandlePlayerDefeated()
        {
            HideResultPanel();
            if (playerAnimator != null) playerAnimator.SetTrigger("death");
            if (playerSpriteRenderer != null) StartCoroutine(BlinkAndHide(playerSpriteRenderer));
        }

        private void HideResultPanel()
        {
            if (resultDisplayCoroutine != null)
            {
                StopCoroutine(resultDisplayCoroutine);
                resultDisplayCoroutine = null;
            }
            if (resultPanel != null)
                resultPanel.SetActive(false);
        }

        private IEnumerator BlinkAndHide(SpriteRenderer spriteRenderer)
        {
            yield return new WaitForSeconds(0.8f);
            for (int i = 0; i < 6; i++)
            {
                spriteRenderer.enabled = !spriteRenderer.enabled;
                yield return new WaitForSeconds(0.16f);
            }
            spriteRenderer.enabled = false;
        }

        private void HandleRoundStarted()
        {
            // 직전 라운드의 Hurt 상태가 마지막 프레임에 머물지 않도록 Idle로 초기화한다.
            ResetAnimatorToIdle(playerAnimator);
            ResetAnimatorToIdle(mobAnimator);

            // 기존 카드 오브젝트 모두 파괴
            foreach (var card in spawnedCards)
            {
                Destroy(card);
            }
            spawnedCards.Clear();

            // 패널 초기화
            resultPanel.SetActive(false);
            UpdateExpressionText("");

            // ✅ 수정: 초기 상태는 RoundController에서 설정
            // statusText는 OnStatusTextUpdated 이벤트로 업데이트됨

            // ✅ 추가: 제출 버튼 초기 비활성화
            submitButton.interactable = false;

            UpdateTimerText(0, 60);
        }

        private static void ResetAnimatorToIdle(Animator animator)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            animator.ResetTrigger("hurt");
            animator.Rebind();
            animator.Update(0f);
        }

        private void HandleCardAdded(Card card, bool isPlayer)
        {
            // 1. 프리팹 생성
            Transform parent = isPlayer ? playerHandContainer : aiHandContainer;
            CardView newCardView = Instantiate(cardPrefab, parent);

            // 2. 프리팹 초기화 (데이터 주입)
            newCardView.Initialize(card, isPlayer);

            // 3. 리스트에 추가하여 관리
            spawnedCards.Add(newCardView.gameObject);
        }

        private void HandleRoundEnded(RoundResult result)
        {
            PlayWinnerAttackAnimation(result.Winner);
            PlayLoserHurtAnimation(result.Winner);
            if (resultDisplayCoroutine != null)
                StopCoroutine(resultDisplayCoroutine);
            resultDisplayCoroutine = StartCoroutine(ShowResultAfterAttack(result));
        }

        private void PlayLoserHurtAnimation(string winner)
        {
            if (winner == "Player")
            {
                if (HasAnimatorParameter(mobAnimator, "hurt"))
                    mobAnimator.SetTrigger("hurt");
            }
            else if (winner == "AI")
            {
                if (HasAnimatorParameter(playerAnimator, "hurt"))
                    playerAnimator.SetTrigger("hurt");
            }
        }

        private static bool HasAnimatorParameter(Animator animator, string parameterName)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return false;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == parameterName)
                    return true;
            }
            return false;
        }

        private IEnumerator ShowResultAfterAttack(RoundResult result)
        {
            resultPanel.SetActive(false);
            yield return new WaitForSeconds(0.85f);
            resultSummaryText.text = result.GetSummary();
            resultDetailText.text = result.GetDetail();
            resultPanel.SetActive(true);
            resultDisplayCoroutine = null;
        }

        private void PlayWinnerAttackAnimation(string winner)
        {
            if (winner == "Player")
            {
                if (playerAnimator != null)
                    playerAnimator.SetTrigger("attack");
                PlayAttackSfx(playerAttackSfx);
            }
            else if (winner == "AI")
            {
                if (mobAnimator != null)
                    mobAnimator.SetTrigger("attack");
                AudioClip clip = bossAttackSfx != null && currentBossIndex < bossAttackSfx.Length
                    ? bossAttackSfx[currentBossIndex]
                    : null;
                PlayAttackSfx(clip);
            }
        }

        private void PlayAttackSfx(AudioClip clip)
        {
            if (attackAudioSource != null && clip != null)
                attackAudioSource.PlayOneShot(clip);
        }

        private void UpdateExpressionText(string expressionText)
        {
            playerExpressionText.text = string.IsNullOrEmpty(expressionText) ? "FORMULA // STANDBY" : expressionText;
        }

        private void UpdateTargetText(int target)
        {
            if (targetText != null)
                targetText.text = $"Target: {target}";
        }



        private void UpdateTimerText(float currentTime, float maxTime)
        {
            float remainingTime = maxTime - currentTime;

            if (remainingTime < 0)
            {
                timerText.text = "00:00";
                timerText.color = Color.red;
            }
            else
            {
                int minutes = Mathf.FloorToInt(remainingTime / 60f);
                int seconds = Mathf.FloorToInt(remainingTime % 60f);
                timerText.text = $"{minutes:00}:{seconds:00}";

                // 30초 이하면 빨간색으로 경고
                if (remainingTime <= 30)
                {
                    timerText.color = Color.red;
                }
                else
                {
                    timerText.color = Color.white;
                }
            }
        }

        private void HandleGameOver(string winner)
        {
            statusText.text = winner == "Player"
                ? "MISSION COMPLETE // 모든 보스 격파"
                : "MISSION FAILED // 연산 코어 정지";
        }

        /// <summary>
        /// ✅ 수정: 제출 가능 여부 업데이트 (버튼만 제어)
        /// </summary>
        private void UpdateSubmitAvailability(bool canSubmit)
        {
            // 제출 버튼만 활성화/비활성화
            submitButton.interactable = canSubmit;

            // 색상 변경 (선택)
            var colors = submitButton.colors;
            colors.normalColor = canSubmit ? Color.white : Color.gray;
            submitButton.colors = colors;
        }

        /// <summary>
        /// ✅ 추가: 상태 텍스트 업데이트
        /// </summary>
        private void UpdateStatusText(string message)
        {
            statusText.text = message;

            // 메시지별 색상 설정
            if (message.Contains("TACTICAL") || message.Contains("STAGE"))
            {
                statusText.color = Color.white;
            }
            else if (message.Contains("LOCKED"))
            {
                statusText.color = Color.cyan;
            }
            else if (message.Contains("READY"))
            {
                statusText.color = Color.green;
            }
            else if (message.Contains("결과"))
            {
                statusText.color = Color.yellow;
            }
            else
            {
                statusText.color = Color.white;
            }
        }

        #endregion
    }
}
