using System;
using Unity.Entities;
using Unity.Mathematics;

public struct PlayerTag : IComponentData { }
public struct EnemyTag : IComponentData { }
public struct ProjectileTag : IComponentData { }
public struct CoinTag : IComponentData { }
public struct ObstacleTag : IComponentData { }
public struct DeadTag : IComponentData { }

public struct Health : IComponentData
{
    public float Value;
    public float Max;
}

public struct Radius : IComponentData
{
    public float Value;
}

public struct MoveSpeed : IComponentData
{
    public float Value;
}

public struct EnemyAttack : IComponentData
{
    public float DamagePerSecond;
    public float Range;
}

public struct FireTimer : IComponentData
{
    public float Interval;
    public float Time;
}

public struct DamageTick : IComponentData
{
    public float Time;
}

public struct ProjectileData : IComponentData
{
    public float Speed;
    public float Damage;
    public float Lifetime;
}

public struct Direction : IComponentData
{
    public float3 Value;
}

public struct CoinData : IComponentData
{
    public int Value;
}

public struct GameState : IComponentData
{
    public int Coins;
    public bool GameOver;
}

public struct InputState : IComponentData
{
    public float2 Move;
}

public struct CameraState : IComponentData
{
    public float3 Position;
    public float OrthoSize;
    public float Aspect;
}

public struct RandomState : IComponentData
{
    public Unity.Mathematics.Random Random;
}

public struct SpawnState : IComponentData
{
    public float TimeToNext;
}

public struct PrototypeLibrary : IComponentData
{
    public Entity Player;
    public Entity Enemy;
    public Entity Projectile;
    public Entity Coin;
    public Entity Obstacle;
}

public struct PlayerReference : IComponentData
{
    public Entity Value;
}

[Serializable]
public struct GameConfig : IComponentData
{
    public float PlayerMaxHealth;
    public float PlayerSpeed;
    public float PlayerRadius;
    public float FireInterval;

    public float ProjectileSpeed;
    public float ProjectileDamage;
    public float ProjectileRadius;
    public float ProjectileLifetime;

    public float EnemyMaxHealth;
    public float EnemySpeed;
    public float EnemyRadius;
    public float EnemyStopDistance;
    public float EnemyDamagePerSecond;
    public float EnemyAttackRange;

    public float SpawnInterval;
    public float SpawnMargin;

    public float CoinRadius;
    public float CoinPickupRadius;
    public float CoinDropChance;

    public int ObstacleCount;
    public float ObstacleRadius;
    public float ObstacleSpawnRadius;
}
