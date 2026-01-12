using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameRestart
{
    public static void RestartActiveScene()
    {
        World.DisposeAllWorlds();
        World.DefaultGameObjectInjectionWorld = null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
