using UnityEngine;

namespace NoUnfairTrapsMod
{
    /// <summary>A hidden object that lives across scenes, to run the short waits in.</summary>
    internal class Runner : MonoBehaviour
    {
        static Runner instance;

        internal static Runner Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("NoUnfairTraps.Runner");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            return instance = go.AddComponent<Runner>();
        }
    }
}
