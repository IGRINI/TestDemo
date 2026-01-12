using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct FireSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<GameState>();
        state.RequireForUpdate<PlayerReference>();
        state.RequireForUpdate<PrototypeLibrary>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var gameState = SystemAPI.GetSingleton<GameState>();
        if (gameState.GameOver)
        {
            return;
        }

        var playerRef = SystemAPI.GetSingleton<PlayerReference>();
        var playerEntity = playerRef.Value;
        if (state.EntityManager.HasComponent<DeadTag>(playerEntity))
        {
            return;
        }

        var fireTimer = SystemAPI.GetComponentRW<FireTimer>(playerEntity);
        fireTimer.ValueRW.Time -= SystemAPI.Time.DeltaTime;
        if (fireTimer.ValueRW.Time > 0f)
        {
            return;
        }

        var playerTransform = SystemAPI.GetComponent<LocalTransform>(playerEntity);
        var config = SystemAPI.GetSingleton<GameConfig>();
        var minDistSq = float.MaxValue;
        var found = false;
        var bestDir = float3.zero;

        foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<EnemyTag>().WithNone<DeadTag>())
        {
            var toEnemy = transform.ValueRO.Position - playerTransform.Position;
            var distSq = math.lengthsq(toEnemy);
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
                bestDir = toEnemy;
                found = true;
            }
        }

        if (!found)
        {
            fireTimer.ValueRW.Time = fireTimer.ValueRW.Interval;
            return;
        }

        var prototypes = SystemAPI.GetSingleton<PrototypeLibrary>();
        var projectile = state.EntityManager.Instantiate(prototypes.Projectile);
        state.EntityManager.SetComponentData(projectile, LocalTransform.FromPositionRotationScale(
            playerTransform.Position,
            quaternion.identity,
            config.ProjectileRadius * 2f));
        state.EntityManager.SetComponentData(projectile, new Direction { Value = math.normalizesafe(bestDir) });

        fireTimer.ValueRW.Time = fireTimer.ValueRW.Interval;
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(FireSystem))]
public partial struct ProjectileMoveSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var deltaTime = SystemAPI.Time.DeltaTime;
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var (transform, projectile, direction, entity) in SystemAPI.Query<RefRW<LocalTransform>, RefRW<ProjectileData>, RefRO<Direction>>().WithAll<ProjectileTag>().WithEntityAccess())
        {
            transform.ValueRW.Position += direction.ValueRO.Value * projectile.ValueRO.Speed * deltaTime;
            projectile.ValueRW.Lifetime -= deltaTime;
            if (projectile.ValueRO.Lifetime <= 0f)
            {
                ecb.DestroyEntity(entity);
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(ProjectileMoveSystem))]
public partial struct ProjectileHitSystem : ISystem
{
    private EntityQuery _enemyQuery;
    private EntityQuery _projectileQuery;

    private struct ProjectileHitJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<LocalTransform> ProjectileTransforms;
        [ReadOnly] public NativeArray<Radius> ProjectileRadii;
        [ReadOnly] public NativeArray<LocalTransform> EnemyTransforms;
        [ReadOnly] public NativeArray<Radius> EnemyRadii;
        [ReadOnly] public NativeParallelMultiHashMap<int, int> EnemyMap;
        public NativeArray<int> HitEnemyIndex;
        public float CellSize;

        public void Execute(int index)
        {
            var pos = ProjectileTransforms[index].Position;
            var radius = ProjectileRadii[index].Value;
            var cell = Cell(pos, CellSize);

            for (var y = -1; y <= 1; y++)
            {
                for (var x = -1; x <= 1; x++)
                {
                    var hash = Hash(cell + new int2(x, y));
                    var iterator = EnemyMap.GetValuesForKey(hash);
                    while (iterator.MoveNext())
                    {
                        var enemyIndex = iterator.Current;
                        var enemyPos = EnemyTransforms[enemyIndex].Position;
                        var combined = radius + EnemyRadii[enemyIndex].Value;
                        if (math.distancesq(pos, enemyPos) <= combined * combined)
                        {
                            HitEnemyIndex[index] = enemyIndex;
                            return;
                        }
                    }
                }
            }
        }
    }

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        _enemyQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<EnemyTag, Health, LocalTransform, Radius>()
            .WithNone<DeadTag>()
            .Build(ref state);
        _projectileQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<ProjectileTag, LocalTransform, Radius, Direction, ProjectileData>()
            .Build(ref state);
        state.RequireForUpdate(_projectileQuery);
    }

    public void OnUpdate(ref SystemState state)
    {
        var enemyCount = _enemyQuery.CalculateEntityCount();
        if (enemyCount == 0)
        {
            return;
        }

        var projectileCount = _projectileQuery.CalculateEntityCount();
        if (projectileCount == 0)
        {
            return;
        }

        var enemyEntities = _enemyQuery.ToEntityArray(Allocator.TempJob);
        var enemyTransforms = _enemyQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
        var enemyRadii = _enemyQuery.ToComponentDataArray<Radius>(Allocator.TempJob);
        var enemyHealths = _enemyQuery.ToComponentDataArray<Health>(Allocator.TempJob);

        var projectileEntities = _projectileQuery.ToEntityArray(Allocator.TempJob);
        var projectileTransforms = _projectileQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
        var projectileRadii = _projectileQuery.ToComponentDataArray<Radius>(Allocator.TempJob);
        var projectileData = _projectileQuery.ToComponentDataArray<ProjectileData>(Allocator.TempJob);

        var config = SystemAPI.GetSingleton<GameConfig>();
        var cellSize = config.EnemyRadius + config.ProjectileRadius;
        var enemyMap = new NativeParallelMultiHashMap<int, int>(enemyCount, Allocator.TempJob);
        for (var i = 0; i < enemyCount; i++)
        {
            var pos = enemyTransforms[i].Position;
            enemyMap.Add(Hash(Cell(pos, cellSize)), i);
        }

        var hitEnemyIndex = new NativeArray<int>(projectileCount, Allocator.TempJob);
        for (var i = 0; i < projectileCount; i++)
        {
            hitEnemyIndex[i] = -1;
        }

        var hitJob = new ProjectileHitJob
        {
            ProjectileTransforms = projectileTransforms,
            ProjectileRadii = projectileRadii,
            EnemyTransforms = enemyTransforms,
            EnemyRadii = enemyRadii,
            EnemyMap = enemyMap,
            HitEnemyIndex = hitEnemyIndex,
            CellSize = cellSize
        };

        var handle = hitJob.Schedule(projectileCount, 64, state.Dependency);
        handle.Complete();

        var enemyDamage = new NativeArray<float>(enemyCount, Allocator.Temp);
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        for (var p = 0; p < projectileCount; p++)
        {
            var hit = hitEnemyIndex[p];
            if (hit < 0)
            {
                continue;
            }

            enemyDamage[hit] += projectileData[p].Damage;
            ecb.DestroyEntity(projectileEntities[p]);
        }

        for (var e = 0; e < enemyCount; e++)
        {
            var damage = enemyDamage[e];
            if (damage <= 0f)
            {
                continue;
            }

            enemyHealths[e] = new Health
            {
                Value = enemyHealths[e].Value - damage,
                Max = enemyHealths[e].Max
            };
        }

        for (var e = 0; e < enemyCount; e++)
        {
            state.EntityManager.SetComponentData(enemyEntities[e], enemyHealths[e]);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();

        enemyEntities.Dispose();
        enemyTransforms.Dispose();
        enemyRadii.Dispose();
        enemyHealths.Dispose();
        projectileEntities.Dispose();
        projectileTransforms.Dispose();
        projectileRadii.Dispose();
        projectileData.Dispose();
        hitEnemyIndex.Dispose();
        enemyMap.Dispose();
        enemyDamage.Dispose();
    }

    private static int Hash(int2 cell)
    {
        return cell.x * 73856093 ^ cell.y * 19349663;
    }

    private static int2 Cell(float3 position, float cellSize)
    {
        return (int2)math.floor(new float2(position.x, position.z) / cellSize);
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(ProjectileHitSystem))]
public partial struct EnemyAttackSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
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

        var playerRef = SystemAPI.GetSingleton<PlayerReference>();
        var playerEntity = playerRef.Value;
        if (state.EntityManager.HasComponent<DeadTag>(playerEntity))
        {
            return;
        }

        var playerTransform = SystemAPI.GetComponent<LocalTransform>(playerEntity);
        var playerRadius = SystemAPI.GetComponent<Radius>(playerEntity).Value;
        var playerHealth = SystemAPI.GetComponentRW<Health>(playerEntity);
        var damageTick = SystemAPI.GetComponentRW<DamageTick>(playerEntity);
        var deltaTime = SystemAPI.Time.DeltaTime;
        var totalDamagePerSecond = 0f;

        foreach (var (transform, attack, radius) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<EnemyAttack>, RefRO<Radius>>().WithAll<EnemyTag>().WithNone<DeadTag>())
        {
            var range = attack.ValueRO.Range + playerRadius + radius.ValueRO.Value;
            if (math.distancesq(transform.ValueRO.Position, playerTransform.Position) <= range * range)
            {
                totalDamagePerSecond += attack.ValueRO.DamagePerSecond;
            }
        }

        if (totalDamagePerSecond <= 0f)
        {
            damageTick.ValueRW.Time = 0f;
            return;
        }

        damageTick.ValueRW.Time += deltaTime;
        while (damageTick.ValueRW.Time >= 1f)
        {
            playerHealth.ValueRW.Value -= totalDamagePerSecond;
            damageTick.ValueRW.Time -= 1f;
        }
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyAttackSystem))]
public partial struct CoinPickupSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameState>();
        state.RequireForUpdate<PlayerReference>();
        state.RequireForUpdate<GameConfig>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var playerRef = SystemAPI.GetSingleton<PlayerReference>();
        var playerEntity = playerRef.Value;
        if (state.EntityManager.HasComponent<DeadTag>(playerEntity))
        {
            return;
        }

        var playerTransform = SystemAPI.GetComponent<LocalTransform>(playerEntity);
        var config = SystemAPI.GetSingleton<GameConfig>();
        var gameState = SystemAPI.GetSingletonRW<GameState>();
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var (transform, entity) in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<CoinTag>().WithEntityAccess())
        {
            var pickup = config.CoinPickupRadius;
            if (math.distancesq(transform.ValueRO.Position, playerTransform.Position) <= pickup * pickup)
            {
                gameState.ValueRW.Coins += 1;
                ecb.DestroyEntity(entity);
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(CoinPickupSystem))]
public partial struct DeathSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GameConfig>();
        state.RequireForUpdate<GameState>();
        state.RequireForUpdate<PlayerReference>();
        state.RequireForUpdate<PrototypeLibrary>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var config = SystemAPI.GetSingleton<GameConfig>();
        var prototypes = SystemAPI.GetSingleton<PrototypeLibrary>();
        var randomState = SystemAPI.GetSingletonRW<RandomState>();
        var gameState = SystemAPI.GetSingletonRW<GameState>();
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var (health, transform, entity) in SystemAPI.Query<RefRO<Health>, RefRO<LocalTransform>>().WithAll<EnemyTag>().WithEntityAccess())
        {
            if (health.ValueRO.Value > 0f)
            {
                continue;
            }

            if (randomState.ValueRW.Random.NextFloat() <= config.CoinDropChance)
            {
                var coin = state.EntityManager.Instantiate(prototypes.Coin);
                state.EntityManager.SetComponentData(coin, LocalTransform.FromPositionRotationScale(
                    transform.ValueRO.Position,
                    quaternion.identity,
                    config.CoinRadius * 2f));
            }

            ecb.DestroyEntity(entity);
        }

        var playerRef = SystemAPI.GetSingleton<PlayerReference>();
        var playerEntity = playerRef.Value;
        var playerHealth = SystemAPI.GetComponent<Health>(playerEntity);
        if (playerHealth.Value <= 0f && !state.EntityManager.HasComponent<DeadTag>(playerEntity))
        {
            gameState.ValueRW.GameOver = true;
            ecb.AddComponent<DeadTag>(playerEntity);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}
