using UnityEngine;
using UnityEngine.SceneManagement;

namespace NNN
{
    /// <summary>専用シーンがアクティブな間だけベンチマークUIを表示する。</summary>
    public static class NNNDebugBootstrap
    {
        private const string DebugScenePath = "Assets/Scenes/NNNHumanBenchmarkDebug.unity";
        private static GameObject root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            // Domain Reload無効時もイベント購読を重複させない。
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            OnActiveSceneChanged(default, SceneManager.GetActiveScene());
        }

        private static void OnActiveSceneChanged(Scene previous, Scene current)
        {
            if (root != null)
            {
                root.SetActive(false);
                Object.Destroy(root);
                root = null;
            }
            if (current.path != DebugScenePath) return;
            root = new GameObject("NNN Debug UI");
            // シーンに所有させ、アンロード時にも確実に破棄する。
            SceneManager.MoveGameObjectToScene(root, current);
            root.AddComponent<NNNDebugUI>();
            root.AddComponent<ObservationDebugRunner>();
        }
    }
}
