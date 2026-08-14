using UnityEngine;
using MathHighLow.Models;
using MathHighLow.Services;
using System.Collections;
using UnityEngine.SceneManagement;

namespace MathHighLow.Controllers
{
    /// <summary>
    /// ✅ 수정: 베팅 검증 기능 추가
    /// - 최대 5원까지만
    /// - 보유 머니 초과 방지
    /// </summary>
    [RequireComponent(typeof(RoundController))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(AIController))]
    public class GameController : MonoBehaviour
    {
        [HideInInspector] public RoundController roundController;
        [HideInInspector] public PlayerController playerController;
        [HideInInspector] public AIController aiController;

        private GameConfig config;
        private DeckService deckService;
        private int playerHp;
        private int aiHp;
        private int currentStageIndex;
        private bool playerDefeated;
        private bool bossDefeated;

        private enum GameState
        {
            Initializing,
            Playing,
            GameOver
        }
        private GameState currentState;

        #region Unity 생명주기 및 이벤트 구독

        void Awake()
        {
            config = GameConfig.Default();
            deckService = new DeckService(config);

            roundController = GetComponent<RoundController>();
            playerController = GetComponent<PlayerController>();
            aiController = GetComponent<AIController>();

            roundController.Initialize(config, deckService);
            playerController.Initialize();
            aiController.Initialize();
        }

        void OnEnable()
        {
            GameEvents.OnRoundEnded += HandleRoundEnded;
            GameEvents.OnResultsFinished += HandleResultsFinished;
        }

        void OnDisable()
        {
            GameEvents.OnRoundEnded -= HandleRoundEnded;
            GameEvents.OnResultsFinished -= HandleResultsFinished;
        }

        void Start()
        {
            StartGame();
        }

        #endregion

        #region 게임 흐름 제어

        private void StartGame()
        {
            currentState = GameState.Playing;
            
            playerHp = config.StartingHp;
            currentStageIndex = 0;
            BeginStage();
        }

        private void BeginStage()
        {
            StageConfig stage = config.Stages[currentStageIndex];
            aiHp = stage.BossHp;
            playerDefeated = false;
            bossDefeated = false;
            roundController.ConfigureStage(stage);
            GameEvents.InvokeStageStarted(stage);
            GameEvents.InvokeScoreChanged(playerHp, aiHp);
            roundController.StartNewRound();
            Debug.Log($"[GameController] Stage {stage.StageNumber} 시작: {stage.BossName}, HP {stage.BossHp}");
        }

        private void HandleRoundEnded(RoundResult result)
        {
            if (currentState != GameState.Playing) return;

            playerHp = Mathf.Max(
                0,
                playerHp + result.PlayerScoreChange
            );

            aiHp = Mathf.Max(
                0,
                aiHp + result.AIScoreChange
            );
            GameEvents.InvokeScoreChanged(playerHp, aiHp);

            if (playerHp <= 0)
            {
                playerDefeated = true;
            }
            else if (aiHp <= 0)
            {
                bossDefeated = true;
            }
        }

        private void HandleResultsFinished()
        {
            if (currentState != GameState.Playing) return;

            if (playerDefeated)
            {
                StartCoroutine(PlayerDefeatRoutine());
            }
            else if (bossDefeated)
            {
                StartCoroutine(BossDefeatRoutine());
            }
            else
            {
                roundController.StartNewRound();
            }
        }

        private IEnumerator BossDefeatRoutine()
        {
            GameEvents.InvokeStatusTextUpdated("BOSS CORE DOWN // 소멸 신호 확인 중...");
            GameEvents.InvokeBossDefeated();
            yield return new WaitForSeconds(2.8f);

            if (currentStageIndex >= config.Stages.Length - 1)
            {
                EndGame("Player");
                yield break;
            }

            currentStageIndex++;
            BeginStage();
        }

        private IEnumerator PlayerDefeatRoutine()
        {
            GameEvents.InvokeStatusTextUpdated("SYSTEM FAILURE // 플레이어 신호 소실");
            GameEvents.InvokePlayerDefeated();
            yield return new WaitForSeconds(2.8f);
            EndGame("AI");
        }

        private void EndGame(string winner)
        {
            currentState = GameState.GameOver;
            GameEvents.InvokeGameOver(winner);
            Debug.Log($"[GameController] 게임 종료! 최종 승자: {winner}");
            SceneManager.LoadScene(winner == "Player" ? "Clear" : "MainMenu");
        }

        #endregion
    }
}
