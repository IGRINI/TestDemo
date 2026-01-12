using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct PlayerMovementSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<GameState>();
        state.RequireForUpdate<InputState>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var gameState = SystemAPI.GetSingleton<GameState>();
        if (gameState.GameOver)
        {
            return;
        }

        var input = SystemAPI.GetSingleton<InputState>().Move;
        var config = SystemAPI.GetSingleton<GameConfig>();
        var deltaTime = SystemAPI.Time.DeltaTime;
        var move = new float3(input.x, 0f, input.y);
        var lengthSq = math.lengthsq(move);
        if (lengthSq > 1f)
        {
            move /= math.sqrt(lengthSq);
        }

        foreach (var transform in SystemAPI.Query<RefRW<LocalTransform>>().WithAll<PlayerTag>().WithNone<DeadTag>())
        {
            transform.ValueRW.Position += move * config.PlayerSpeed * deltaTime;
        }
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(PlayerMovementSystem))]
public partial struct EnemyMovementSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<GameState>();
        state.RequireForUpdate<PlayerReference>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var gameState = SystemAPI.GetSingleton<GameState>();
        if (gameState.GameOver)
        {
            return;
        }

        var config = SystemAPI.GetSingleton<GameConfig>();
        var playerRef = SystemAPI.GetSingleton<PlayerReference>();
        var playerTransform = SystemAPI.GetComponent<LocalTransform>(playerRef.Value);

        var deltaTime = SystemAPI.Time.DeltaTime;
        foreach (var transform in SystemAPI.Query<RefRW<LocalTransform>>().WithAll<EnemyTag>().WithNone<DeadTag>())
        {
            var toPlayer = playerTransform.Position - transform.ValueRO.Position;
            var distSq = math.lengthsq(toPlayer);
            var stopDist = config.EnemyStopDistance;
            if (distSq <= stopDist * stopDist)
            {
                continue;
            }

            var invDist = math.rsqrt(distSq);
            var dir = toPlayer * invDist;
            transform.ValueRW.Position += dir * config.EnemySpeed * deltaTime;
        }
    }
}
