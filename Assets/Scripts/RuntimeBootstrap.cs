using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public sealed class RuntimeBootstrap : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private UIDocument hudDocument;
    [SerializeField] private PanelSettings panelSettings;
    [SerializeField] private VisualTreeAsset hudUxml;
    [SerializeField] private HudView hudView;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GameSettings gameSettings;
    [Header("Render Assets")]
    [SerializeField] private Mesh renderMesh;
    [SerializeField] private Material playerMaterial;
    [SerializeField] private Material enemyMaterial;
    [SerializeField] private Material projectileMaterial;
    [SerializeField] private Material coinMaterial;
    [SerializeField] private Material obstacleMaterial;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 15f, 0f);
    [SerializeField] private Vector3 cameraEuler = new Vector3(90f, 0f, 0f);

    private InputAction _move;
    private EntityManager _entityManager;
    private Entity _inputEntity;
    private Entity _cameraEntity;
    private EntityQuery _playerQuery;
    private EntityQuery _gameStateQuery;
    private EntityQuery _configQuery;
    private EntityQuery _renderAssetsQuery;

    public Vector2 MoveValue { get; private set; }

    private void Awake()
    {
        SetupInput();
        SetupUi();
        SetupEcsBridge();
    }

    private void OnDestroy()
    {
        _move.performed -= OnMove;
        _move.canceled -= OnMove;
        _move.Disable();
    }

    private void Update()
    {
        _entityManager.SetComponentData(_inputEntity, new InputState { Move = MoveValue });
        UpdateCamera();
        UpdateHud();
    }

    private void SetupInput()
    {
        _move = moveAction.action;

        _move.performed += OnMove;
        _move.canceled += OnMove;
        _move.Enable();
    }

    private void SetupUi()
    {
        hudDocument.panelSettings = panelSettings;
        hudDocument.visualTreeAsset = hudUxml;
    }

    private void SetupEcsBridge()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
        {
            DefaultWorldInitialization.Initialize("Default World", false);
            world = World.DefaultGameObjectInjectionWorld;
        }

        _entityManager = world.EntityManager;
        _inputEntity = _entityManager.CreateEntity(typeof(InputState));
        _cameraEntity = _entityManager.CreateEntity(typeof(CameraState));
        _playerQuery = _entityManager.CreateEntityQuery(typeof(PlayerTag), typeof(LocalTransform), typeof(Health));
        _gameStateQuery = _entityManager.CreateEntityQuery(typeof(GameState));
        _configQuery = _entityManager.CreateEntityQuery(typeof(GameConfig));
        _renderAssetsQuery = _entityManager.CreateEntityQuery(typeof(RenderAssets));
        EnsureGameConfig();
        EnsureRenderAssets();
    }

    private void EnsureGameConfig()
    {
        if (!_configQuery.IsEmpty)
        {
            var existing = _configQuery.GetSingletonEntity();
            _entityManager.SetComponentData(existing, gameSettings.Build());
            return;
        }

        var entity = _entityManager.CreateEntity(typeof(GameConfig));
        _entityManager.SetComponentData(entity, gameSettings.Build());
    }

    private void EnsureRenderAssets()
    {
        if (!_renderAssetsQuery.IsEmpty)
        {
            return;
        }

        var materials = new[]
        {
            playerMaterial,
            enemyMaterial,
            projectileMaterial,
            coinMaterial,
            obstacleMaterial
        };

        var renderMeshArray = new RenderMeshArray(materials, new[] { renderMesh });
        var renderAssetsEntity = _entityManager.CreateEntity();
        _entityManager.AddComponentObject(renderAssetsEntity, new RenderAssets
        {
            Mesh = renderMesh,
            Materials = materials,
            RenderMeshArray = renderMeshArray
        });
    }

    private void UpdateCamera()
    {
        if (!_playerQuery.IsEmpty)
        {
            var playerTransform = _playerQuery.GetSingleton<LocalTransform>();
            var playerPos = playerTransform.Position;
            mainCamera.transform.position = new Vector3(playerPos.x, playerPos.y, playerPos.z) + cameraOffset;
            mainCamera.transform.rotation = Quaternion.Euler(cameraEuler);
        }

        var camPos = mainCamera.transform.position;
        _entityManager.SetComponentData(_cameraEntity, new CameraState
        {
            Position = new float3(camPos.x, camPos.y, camPos.z),
            OrthoSize = mainCamera.orthographicSize,
            Aspect = mainCamera.aspect
        });
    }

    private void UpdateHud()
    {
        if (_gameStateQuery.IsEmpty || _playerQuery.IsEmpty)
        {
            return;
        }

        var gameState = _gameStateQuery.GetSingleton<GameState>();
        var playerHealth = _playerQuery.GetSingleton<Health>();
        hudView.SetHealth((int)math.ceil(playerHealth.Value));
        hudView.SetCoins(gameState.Coins);
        hudView.SetGameOver(gameState.GameOver);
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        MoveValue = context.ReadValue<Vector2>();
    }
}
