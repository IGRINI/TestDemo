using System;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(InitializationSystemGroup))]
[UpdateAfter(typeof(PrototypeSystem))]
public partial struct GameBootstrapSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<PrototypeLibrary>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (SystemAPI.HasSingleton<GameState>())
        {
            return;
        }

        var config = SystemAPI.GetSingleton<GameConfig>();
        var prototypes = SystemAPI.GetSingleton<PrototypeLibrary>();
        var em = state.EntityManager;

        var worldEntity = em.CreateEntity();
        em.AddComponentData(worldEntity, new GameState { Coins = 0, GameOver = false });
        em.AddComponentData(worldEntity, new SpawnState { TimeToNext = config.SpawnInterval });

        var seed = (uint)DateTime.UtcNow.Ticks;
        if (seed == 0)
        {
            seed = 1;
        }
        em.AddComponentData(worldEntity, new RandomState { Random = Unity.Mathematics.Random.CreateFromIndex(seed) });

        var player = em.Instantiate(prototypes.Player);
        em.SetComponentData(player, LocalTransform.FromPositionRotationScale(float3.zero, quaternion.identity, config.PlayerRadius * 2f));
        em.AddComponentData(worldEntity, new PlayerReference { Value = player });

        for (var i = 0; i < config.ObstacleCount; i++)
        {
            var obstacle = em.Instantiate(prototypes.Obstacle);
            var pos = RandomInsideCircle(ref seed, config.ObstacleSpawnRadius);
            em.SetComponentData(obstacle, LocalTransform.FromPositionRotationScale(new float3(pos.x, 0f, pos.y), quaternion.identity, config.ObstacleRadius * 2f));
        }
    }

    private static float2 RandomInsideCircle(ref uint seed, float radius)
    {
        var random = Unity.Mathematics.Random.CreateFromIndex(seed++);
        var angle = random.NextFloat(0f, math.PI * 2f);
        var dist = math.sqrt(random.NextFloat()) * radius;
        return new float2(math.cos(angle), math.sin(angle)) * dist;
    }
}
