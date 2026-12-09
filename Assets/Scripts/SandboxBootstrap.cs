using UnityEngine;

/// <summary>Creates the prototype manager automatically, so an empty scene is enough to press Play.</summary>
public sealed class SandboxBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateGame()
    {
        if (Object.FindFirstObjectByType<SandboxGame>() != null) return;
        new GameObject("Sandbox Game").AddComponent<SandboxGame>();
    }
}
