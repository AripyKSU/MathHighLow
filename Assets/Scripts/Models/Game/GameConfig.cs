namespace MathHighLow.Models
{
    /// <summary>

    /// 게임의 모든 설정값을 관리합니다.
    /// 이렇게 하면 밸런스 조정이 쉬워집니다.
    /// </summary>
    [System.Serializable]
    public class GameConfig
    {
        // 시간 설정
        public float DealInterval = 0.2f;           // 카드 분배 간격
        public float SubmissionUnlockTime = 10f;    // 제출 잠금 시간
        public float RoundDuration = 60f;           // 라운드 제한 시간
        public float ResultsDisplayDuration = 10f;  // 결과 표시 시간

        // 카드 설정
        public int InitialCardCount = 3;            // 초기 카드 수
        public int NumberCopiesPerValue = 4;        // 숫자당 카드 복사본 수
        public int MultiplyCardsPerRound = 2;       // 라운드당 × 카드 수
        public int SquareRootCardsPerRound = 2;     // 라운드당 √ 카드 수

        // 게임 룰
        public int StartingHp = 40;            // 플레이어 초기 체력
        public int[] TargetValues = { 1, 20 };      // 목표값 옵션
        public StageConfig[] Stages =
        {
            new StageConfig(1, 60f, 10f, 10, 3, "SCRAP REAPER"),
            new StageConfig(2, 40f, 10f, 15, 2, "IRON HOWITZER"),
            new StageConfig(3, 20f, 10f, 20, 1, "OMEGA SENTINEL")
        };

        /// <summary>
        /// 기본 설정을 반환합니다.
        /// </summary>
        public static GameConfig Default()
        {
            return new GameConfig();
        }

        /// <summary>
        /// 쉬운 난이도 설정
        /// </summary>
        public static GameConfig Easy()
        {
            return new GameConfig
            {
                RoundDuration = 300f,
                SubmissionUnlockTime = 10f,
                StartingHp = 30,
                TargetValues = new[] { 5, 10 }
            };
        }

        /// <summary>
        /// 어려운 난이도 설정
        /// </summary>
        public static GameConfig Hard()
        {
            return new GameConfig
            {
                RoundDuration = 120f,
                SubmissionUnlockTime = 10f,
                StartingHp = 15,
                TargetValues = new[] { 1, 50, 100 }
            };
        }
    }

    [System.Serializable]
    public class StageConfig
    {
        public int StageNumber;
        public float RoundDuration;
        public float SubmissionUnlockTime;
        public int BossHp;
        public int AiChoiceRank;
        public string BossName;

        public StageConfig(int stageNumber, float roundDuration, float submissionUnlockTime,
            int bossHp, int aiChoiceRank, string bossName)
        {
            StageNumber = stageNumber;
            RoundDuration = roundDuration;
            SubmissionUnlockTime = submissionUnlockTime;
            BossHp = bossHp;
            AiChoiceRank = aiChoiceRank;
            BossName = bossName;
        }
    }

    /// <summary>
    /// [학습 포인트] 결과 데이터 구조
    /// 
    /// 한 라운드의 결과를 담는 데이터 클래스입니다.
    /// 승패 판정, 점수 변동 등의 정보를 포함합니다.
    /// </summary>
    [System.Serializable]
    public class RoundResult
    {
        /// <summary>
        /// 목표값
        /// </summary>
        public int Target { get; set; }

        /// <summary>
        /// 베팅 금액
        /// </summary>
        public int Damage { get; set; }

        /// <summary>
        /// 플레이어 수식
        /// </summary>
        public string PlayerExpression { get; set; }

        /// <summary>
        /// 플레이어 계산 결과
        /// </summary>
        public float PlayerValue { get; set; }

        /// <summary>
        /// 플레이어 차이 (|결과 - 목표|)
        /// </summary>
        public float PlayerDifference { get; set; }

        /// <summary>
        /// 플레이어 에러 메시지
        /// </summary>
        public string PlayerError { get; set; }

        /// <summary>
        /// AI 수식
        /// </summary>
        public string AIExpression { get; set; }

        /// <summary>
        /// AI 계산 결과
        /// </summary>
        public float AIValue { get; set; }

        /// <summary>
        /// AI 차이
        /// </summary>
        public float AIDifference { get; set; }

        /// <summary>
        /// AI 에러 메시지
        /// </summary>
        public string AIError { get; set; }

        /// <summary>
        /// 승자 ("Player", "AI", "Draw", "Invalid")
        /// </summary>
        public string Winner { get; set; }

        /// <summary>
        /// 플레이어 점수 변화
        /// </summary>
        public int PlayerScoreChange { get; set; }

        /// <summary>
        /// AI 점수 변화
        /// </summary>
        public int AIScoreChange { get; set; }

        /// <summary>
        /// 생성자
        /// </summary>
        public RoundResult()
        {
            PlayerExpression = "";
            AIExpression = "";
            PlayerError = "";
            AIError = "";
            Winner = "Invalid";
        }

        /// <summary>
        /// 결과 요약 문자열
        /// </summary>
        public string GetSummary()
        {
            return Winner switch
            {
                "Player" => $"CALC STRIKE // 보스에게 {Damage} 피해",
                "AI" => $"SYSTEM BREACH // 플레이어에게 {Damage} 피해",
                "Draw" => "DEADLOCK // 피해 없음",
                _ => "FORMULA ERROR // 라운드 무효"
            };
        }

        /// <summary>
        /// 상세 결과 문자열
        /// </summary>
        public string GetDetail()
        {
            string detail = $"TARGET {Target}  |  DAMAGE {Damage}\n";
            
            if (!string.IsNullOrEmpty(PlayerError))
            {
                detail += $"PLAYER // {PlayerError}\n";
            }
            else
            {
                detail += $"PLAYER // {PlayerExpression} = {PlayerValue:F2}  [Δ {PlayerDifference:F2}]\n";
            }

            if (!string.IsNullOrEmpty(AIError))
            {
                detail += $"BOSS AI // {AIError}";
            }
            else
            {
                detail += $"BOSS AI // {AIExpression} = {AIValue:F2}  [Δ {AIDifference:F2}]";
            }

            return detail;
        }
    }
}
