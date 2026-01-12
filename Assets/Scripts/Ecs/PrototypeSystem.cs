using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial struct PrototypeSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<RenderAssets>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (SystemAPI.HasSingleton<PrototypeLibrary>())
        {
            return;
        }

        var config = SystemAPI.GetSingleton<GameConfig>();
        var assets = SystemAPI.ManagedAPI.GetSingleton<RenderAssets>();
        var em = state.EntityManager;

        var prototypes = new PrototypeLibrary
        {
            Player = CreatePlayerPrototype(em, config, assets),
            Enemy = CreateEnemyPrototype(em, config, assets),
            Projectile = CreateProjectilePrototype(em, config, assets),
            Coin = CreateCoinPrototype(em, config, assets),
            Obstacle = CreateObstaclePrototype(em, config, assets)
        };

        var libraryEntity = em.CreateEntity();
        em.AddComponentData(libraryEntity, prototypes);
    }

    private static Entity CreatePlayerPrototype(EntityManager em, GameConfig config, RenderAssets assets)
    {
        var entity = em.CreateEntity();
        em.AddComponentData(entity, new PlayerTag());
        em.AddComponentData(entity, new Health { Value = config.PlayerMaxHealth, Max = config.PlayerMaxHealth });
        em.AddComponentData(entity, new Radius { Value = config.PlayerRadius });
        em.AddComponentData(entity, new MoveSpeed { Value = config.PlayerSpeed });
        em.AddComponentData(entity, new FireTimer { Interval = config.FireInterval, Time = config.FireInterval });
        em.AddComponentData(entity, new DamageTick { Time = 0f });
        em.AddComponentData(entity, LocalTransform.FromPositionRotationScale(float3.zero, quaternion.identity, config.PlayerRadius * 2f));
        em.AddComponentData(entity, new Prefab());

        AddRenderComponents(em, entity, assets, RenderMaterialIndex.Player);
        return entity;
    }

    private static Entity CreateEnemyPrototype(EntityManager em, GameConfig config, RenderAssets assets)
    {
        var entity = em.CreateEntity();
        em.AddComponentData(entity, new EnemyTag());
        em.AddComponentData(entity, new Health { Value = config.EnemyMaxHealth, Max = config.EnemyMaxHealth });
        em.AddComponentData(entity, new Radius { Value = config.EnemyRadius });
        em.AddComponentData(entity, new MoveSpeed { Value = config.EnemySpeed });
        em.AddComponentData(entity, new EnemyAttack { DamagePerSecond = config.EnemyDamagePerSecond, Range = config.EnemyAttackRange });
        em.AddComponentData(entity, LocalTransform.FromPositionRotationScale(float3.zero, quaternion.identity, config.EnemyRadius * 2f));
        em.AddComponentData(entity, new Prefab());

        AddRenderComponents(em, entity, assets, RenderMaterialIndex.Enemy);
        return entity;
    }

    private static Entity CreateProjectilePrototype(EntityManager em, GameConfig config, RenderAssets assets)
    {
        var entity = em.CreateEntity();
        em.AddComponentData(entity, new ProjectileTag());
        em.AddComponentData(entity, new Radius { Value = config.ProjectileRadius });
        em.AddComponentData(entity, new ProjectileData
        {
            Speed = config.ProjectileSpeed,
            Damage = config.ProjectileDamage,
            Lifetime = config.ProjectileLifetime
        });
        em.AddComponentData(entity, new Direction { Value = float3.zero });
        em.AddComponentData(entity, LocalTransform.FromPositionRotationScale(float3.zero, quaternion.identity, config.ProjectileRadius * 2f));
        em.AddComponentData(entity, new Prefab());

        AddRenderComponents(em, entity, assets, RenderMaterialIndex.Projectile);
        return entity;
    }

    private static Entity CreateCoinPrototype(EntityManager em, GameConfig config, RenderAssets assets)
    {
        var entity = em.CreateEntity();
        em.AddComponentData(entity, new CoinTag());
        em.AddComponentData(entity, new Radius { Value = config.CoinRadius });
        em.AddComponentData(entity, new CoinData { Value = 1 });
        em.AddComponentData(entity, LocalTransform.FromPositionRotationScale(float3.zero, quaternion.identity, config.CoinRadius * 2f));
        em.AddComponentData(entity, new Prefab());

        AddRenderComponents(em, entity, assets, RenderMaterialIndex.Coin);
        return entity;
    }

    private static Entity CreateObstaclePrototype(EntityManager em, GameConfig config, RenderAssets assets)
    {
        var entity = em.CreateEntity();
        em.AddComponentData(entity, new ObstacleTag());
        em.AddComponentData(entity, new Radius { Value = config.ObstacleRadius });
        em.AddComponentData(entity, LocalTransform.FromPositionRotationScale(float3.zero, quaternion.identity, config.ObstacleRadius * 2f));
        em.AddComponentData(entity, new Prefab());

        AddRenderComponents(em, entity, assets, RenderMaterialIndex.Obstacle);
        return entity;
    }

    private static void AddRenderComponents(EntityManager em, Entity entity, RenderAssets assets, int materialIndex)
    {
        var description = new RenderMeshDescription(
            ShadowCastingMode.Off,
            receiveShadows: false,
            motionVectorGenerationMode: MotionVectorGenerationMode.Camera,
            layer: 0,
            renderingLayerMask: 0xffffffff,
            lightProbeUsage: LightProbeUsage.Off,
            staticShadowCaster: false
        );

        var materialMeshInfo = MaterialMeshInfo.FromRenderMeshArrayIndices(materialIndex, 0);
        RenderMeshUtility.AddComponents(entity, em, description, assets.RenderMeshArray, materialMeshInfo);
    }
}
