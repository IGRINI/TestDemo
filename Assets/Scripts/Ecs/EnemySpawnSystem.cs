using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct EnemySpawnSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<PrototypeLibrary>();
        state.RequireForUpdate<GameState>();
        state.RequireForUpdate<CameraState>();
        state.RequireForUpdate<SpawnState>();
        state.RequireForUpdate<RandomState>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var gameState = SystemAPI.GetSingleton<GameState>();
        if (gameState.GameOver)
        {
            return;
        }

        var spawnState = SystemAPI.GetSingletonRW<SpawnState>();
        spawnState.ValueRW.TimeToNext -= SystemAPI.Time.DeltaTime;
        if (spawnState.ValueRW.TimeToNext > 0f)
        {
            return;
        }

        var config = SystemAPI.GetSingleton<GameConfig>();
        spawnState.ValueRW.TimeToNext = config.SpawnInterval;

        var randomState = SystemAPI.GetSingletonRW<RandomState>();
        var cameraState = SystemAPI.GetSingleton<CameraState>();
        var prototypes = SystemAPI.GetSingleton<PrototypeLibrary>();
        var em = state.EntityManager;

        var spawnPos = GetSpawnPosition(ref randomState.ValueRW.Random, cameraState, config.SpawnMargin);
        var enemy = em.Instantiate(prototypes.Enemy);
        em.SetComponentData(enemy, LocalTransform.FromPositionRotationScale(spawnPos, quaternion.identity, config.EnemyRadius * 2f));
    }

    private static float3 GetSpawnPosition(ref Random random, CameraState camera, float margin)
    {
        var halfHeight = camera.OrthoSize;
        var halfWidth = camera.OrthoSize * camera.Aspect;

        var xMin = camera.Position.x - halfWidth - margin;
        var xMax = camera.Position.x + halfWidth + margin;
        var zMin = camera.Position.z - halfHeight - margin;
        var zMax = camera.Position.z + halfHeight + margin;

        var side = random.NextInt(4);
        return side switch
        {
            0 => new float3(xMin, 0f, random.NextFloat(zMin, zMax)),
            1 => new float3(xMax, 0f, random.NextFloat(zMin, zMax)),
            2 => new float3(random.NextFloat(xMin, xMax), 0f, zMax),
            _ => new float3(random.NextFloat(xMin, xMax), 0f, zMin)
        };
    }
}
