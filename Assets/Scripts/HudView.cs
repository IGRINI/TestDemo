using UnityEngine;
using UnityEngine.UIElements;

public sealed class HudView : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;

    private Label _healthLabel;
    private Label _coinsLabel;
    private VisualElement _gameOverRoot;
    private Button _restartButton;

    private void OnEnable()
    {
        var root = uiDocument.rootVisualElement;

        if (root.childCount == 0)
        {
            root.Add(uiDocument.visualTreeAsset.CloneTree());
        }

        _healthLabel = root.Q<Label>("health-value");
        _coinsLabel = root.Q<Label>("coins-value");
        _gameOverRoot = root.Q<VisualElement>("gameover-root");
        _restartButton = root.Q<Button>("restart-button");
        _restartButton.RegisterCallback<ClickEvent>(OnRestartClicked);

        SetHealth(100);
        SetCoins(0);
        SetGameOver(false);
    }

    public void SetHealth(int value)
    {
        _healthLabel.text = value.ToString();
    }

    public void SetCoins(int value)
    {
        _coinsLabel.text = value.ToString();
    }

    public void SetGameOver(bool isVisible)
    {
        _gameOverRoot.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void OnDisable()
    {
        _restartButton.UnregisterCallback<ClickEvent>(OnRestartClicked);
    }

    private void OnRestartClicked(ClickEvent _)
    {
        GameRestart.RestartActiveScene();
    }
}
