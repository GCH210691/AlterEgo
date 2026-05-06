using UnityEngine;

public class EndlessScoreTracker : MonoBehaviour
{
    // ─── Reward formula ─────────────────────────────────────────────────
    // Linear baseline + flat per-boss-kill bonus. Tweak in inspector via
    // serialized fields below if needed. Defaults match the design spec:
    //   coin = waves * 10                (+ 200 per boss killed)
    //   xp   = waves * 25                (+ 500 per boss killed)
    // Minimum 1 wave to earn anything (instant-death runs pay 0).
    [Header("Endless Rewards")]
    [SerializeField] private int coinPerWave        = 10;
    [SerializeField] private int xpPerWave          = 25;
    [SerializeField] private int coinPerBossKilled  = 200;
    [SerializeField] private int xpPerBossKilled    = 500;
    [SerializeField] private int minWavesToReward   = 1;

    public static int WavesSpawned { get; private set; } = 0;
    public static int BossesKilled { get; private set; } = 0;
    public static float TimeAlive { get; private set; } = 0f;
    public static int HighScore { get; private set; } = 0;

    /// <summary>
    /// Last reward payout, exposed so the game-over UI can show
    /// "+N coin / +M XP" without recomputing.
    /// </summary>
    public static int LastCoinAwarded { get; private set; } = 0;
    public static int LastXpAwarded   { get; private set; } = 0;

    private static EndlessScoreTracker instance;
    private bool isRunning = false;
    private bool rewardsGranted = false;

    private void Awake()
    {
        instance = this;
        HighScore = PlayerPrefs.GetInt("EndlessHighScore", 0);
    }

    private void Update()
    {
        if (!isRunning) return;
        TimeAlive += Time.deltaTime;
    }

    public void StartTracking()
    {
        WavesSpawned    = 0;
        BossesKilled    = 0;
        TimeAlive       = 0f;
        LastCoinAwarded = 0;
        LastXpAwarded   = 0;
        rewardsGranted  = false;
        isRunning       = true;
    }

    public static void NotifyWaveSpawned()
    {
        WavesSpawned++;
    }

    /// <summary>Called by EnemyWaveLoopSpawner when an endless-cycle boss dies.</summary>
    public static void NotifyBossKilled()
    {
        BossesKilled++;
    }

    public void StopTracking()
    {
        if (!isRunning && rewardsGranted) return;
        isRunning = false;

        // High score
        if (WavesSpawned > HighScore)
        {
            HighScore = WavesSpawned;
            PlayerPrefs.SetInt("EndlessHighScore", HighScore);
            PlayerPrefs.Save();
        }

        // Rewards (granted once per run)
        if (rewardsGranted) return;
        rewardsGranted = true;
        GrantRewards();
    }

    private void GrantRewards()
    {
        if (WavesSpawned < minWavesToReward)
        {
            LastCoinAwarded = 0;
            LastXpAwarded   = 0;
            Debug.Log($"[EndlessScoreTracker] No reward — survived {WavesSpawned} wave(s), need {minWavesToReward}.");
            return;
        }

        int coin = WavesSpawned * coinPerWave + BossesKilled * coinPerBossKilled;
        int xp   = WavesSpawned * xpPerWave   + BossesKilled * xpPerBossKilled;

        LastCoinAwarded = coin;
        LastXpAwarded   = xp;

        if (coin > 0) PlayerProfileService.AddCoin(coin);

        // XP goes to whichever ship the player ran with.
        int shipId = GameSession.SelectedShip != null ? GameSession.SelectedShip.shipId : 1;
        if (xp > 0) PlayerProfileService.AddShipXp(shipId, xp);

        Debug.Log($"[EndlessScoreTracker] Reward granted — waves={WavesSpawned}, bossKills={BossesKilled} → +{coin} coin, +{xp} XP to ship {shipId}.");
    }
}
