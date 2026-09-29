using UnityEngine;

namespace PanicKitchen.Core
{
    public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        [SerializeField] private bool dontDestroyOnLoad = false;
        private static T instance;

        public static T Instance => instance;

        protected virtual void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this as T;

            if (dontDestroyOnLoad)
            {
                // Nếu là child thì KHÔNG tách ra — parent root sẽ xử lý DontDestroyOnLoad.
                // Nếu là root thì tách (nếu có parent) rồi đánh dấu DontDestroyOnLoad.
                if (transform.parent != null)
                {
                    Debug.LogWarning($"[Singleton] {typeof(T).Name} là child — DontDestroyOnLoad do parent root quản lý. Bỏ tích dontDestroyOnLoad đi để tắt cảnh báo này.");
                }
                else
                {
                    DontDestroyOnLoad(gameObject);
                }
            }
        }
    }
}
