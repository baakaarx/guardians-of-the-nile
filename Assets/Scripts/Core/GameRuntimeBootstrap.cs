using UnityEngine;

namespace Nile
{
    /// <summary>Installs the meta-game services without requiring edits to the existing scene asset.</summary>
    public static class GameRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateRuntime()
        {
            if (GameRuntime.Instance != null) return;
            var root = new GameObject("Nile Game Runtime");
            root.AddComponent<GameRuntime>();
            root.AddComponent<CityManagementUI>();
        }
    }
}
