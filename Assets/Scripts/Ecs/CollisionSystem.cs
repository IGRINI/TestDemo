using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyMovementSystem))]
public partial struct CollisionSystem : ISystem
{
    private EntityQuery _dynamicQuery;
    private EntityQuery _obstacleQuery;

    public void OnCreate(ref SystemState state)
    {
        _dynamicQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<LocalTransform, Radius>()
            .WithAny<PlayerTag, EnemyTag>()
            .WithNone<DeadTag, Prefab>()
            .Build(ref state);

        _obstacleQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithAll<LocalTransform, Radius, ObstacleTag>()
            .WithNone<Prefab>()
            .Build(ref state);

        state.RequireForUpdate(_dynamicQuery);
    }

    public void OnUpdate(ref SystemState state)
    {
        var dynamicEntities = _dynamicQuery.ToEntityArray(Allocator.Temp);
        var dynamicTransforms = _dynamicQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        var dynamicRadii = _dynamicQuery.ToComponentDataArray<Radius>(Allocator.Temp);

        var obstacleTransforms = _obstacleQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        var obstacleRadii = _obstacleQuery.ToComponentDataArray<Radius>(Allocator.Temp);

        for (var i = 0; i < dynamicEntities.Length; i++)
        {
            var pos = dynamicTransforms[i].Position;
            var radius = dynamicRadii[i].Value;

            for (var o = 0; o < obstacleTransforms.Length; o++)
            {
                var delta = new float2(pos.x - obstacleTransforms[o].Position.x, pos.z - obstacleTransforms[o].Position.z);
                var distSq = math.lengthsq(delta);
                var minDist = radius + obstacleRadii[o].Value;
                if (distSq < minDist * minDist && distSq > 0f)
                {
                    var invDist = math.rsqrt(distSq);
                    var dist = distSq * invDist;
                    var push = (minDist - dist) * (delta * invDist);
                    pos.x += push.x;
                    pos.z += push.y;
                }
            }

            var updated = dynamicTransforms[i];
            updated.Position = pos;
            dynamicTransforms[i] = updated;
        }

        for (var i = 0; i < dynamicEntities.Length; i++)
        {
            for (var j = i + 1; j < dynamicEntities.Length; j++)
            {
                var posA = dynamicTransforms[i].Position;
                var posB = dynamicTransforms[j].Position;
                var delta = new float2(posA.x - posB.x, posA.z - posB.z);
                var distSq = math.lengthsq(delta);
                var minDist = dynamicRadii[i].Value + dynamicRadii[j].Value;
                if (distSq < minDist * minDist && distSq > 0f)
                {
                    var invDist = math.rsqrt(distSq);
                    var dist = distSq * invDist;
                    var push = (minDist - dist) * (delta * invDist) * 0.5f;
                    posA.x += push.x;
                    posA.z += push.y;
                    posB.x -= push.x;
                    posB.z -= push.y;
                    var updatedA = dynamicTransforms[i];
                    updatedA.Position = posA;
                    dynamicTransforms[i] = updatedA;

                    var updatedB = dynamicTransforms[j];
                    updatedB.Position = posB;
                    dynamicTransforms[j] = updatedB;
                }
            }
        }

        for (var i = 0; i < dynamicEntities.Length; i++)
        {
            state.EntityManager.SetComponentData(dynamicEntities[i], dynamicTransforms[i]);
        }

        dynamicEntities.Dispose();
        dynamicTransforms.Dispose();
        dynamicRadii.Dispose();
        obstacleTransforms.Dispose();
        obstacleRadii.Dispose();
    }
}
