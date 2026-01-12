using UnityEngine;

[CreateAssetMenu(menuName = "TestDemo/Game Settings", fileName = "GameSettings")]
public sealed class GameSettings : ScriptableObject
{
    [SerializeField] private GameConfig config = new GameConfig
    {
        PlayerMaxHealth = 100f,
        PlayerSpeed = 5f,
        PlayerRadius = 0.5f,
        FireInterval = 1f,

        ProjectileSpeed = 10f,
        ProjectileDamage = 25f,
        ProjectileRadius = 0.15f,
        ProjectileLifetime = 5f,

        EnemyMaxHealth = 100f,
        EnemySpeed = 3f,
        EnemyRadius = 0.5f,
        EnemyStopDistance = 0.8f,
        EnemyDamagePerSecond = 5f,
        EnemyAttackRange = 0.9f,

        SpawnInterval = 7f,
        SpawnMargin = 3f,

        CoinRadius = 0.25f,
        CoinPickupRadius = 0.7f,
        CoinDropChance = 0.5f,

        ObstacleCount = 4,
        ObstacleRadius = 0.75f,
        ObstacleSpawnRadius = 8f
    };

    public GameConfig Build() => config;
}
