using Unity.Entities;
using Unity.Rendering;
using UnityEngine;

public sealed class RenderAssets : IComponentData
{
    public Mesh Mesh;
    public Material[] Materials;
    public RenderMeshArray RenderMeshArray;
}

public static class RenderMaterialIndex
{
    public const int Player = 0;
    public const int Enemy = 1;
    public const int Projectile = 2;
    public const int Coin = 3;
    public const int Obstacle = 4;
}
