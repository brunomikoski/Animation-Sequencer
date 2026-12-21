using UnityEditor;
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    public class EditorDefaultResourceSingleton<T> : ScriptableObject where T : ScriptableObject
    {
        private static T instance;

        static EditorDefaultResourceSingleton()
        {
            EditorApplication.projectChanged += ForgetFallback;
        }

        public static T Instance
        {
            get
            {
                if (instance != null)
                    return instance;

                if (!TryToLoadInstance(out instance))
                {
                    instance = CreateInstance<T>();
                    instance.hideFlags = HideFlags.HideAndDontSave;
                }

                return instance;
            }
        }

        private static void ForgetFallback()
        {
            if (instance != null && !EditorUtility.IsPersistent(instance))
                DestroyImmediate(instance);
        }

        public static bool Exist() => TryToLoadInstance(out _);

        private static bool TryToLoadInstance(out T result)
        {
            string[] assets = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            result = null;
            if (assets.Length == 0)
                return false;

            result = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(assets[0]));
            return result != null;
        }
    }
}
