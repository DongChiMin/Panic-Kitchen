using System;
using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Gameplay.Ambient
{
    /// <summary>
    /// Gắn <see cref="AmbientSway"/> lên các object của layout theo tên (vd. "Leaves" của cây) — layout do tool sinh lại nên
    /// không sửa prefab layout; quy tắc cấu hình ngay trên prefab ambient.
    /// </summary>
    public class AmbientSwayBinder : MonoBehaviour
    {
        [Serializable]
        public class Rule
        {
            public string objectName = "Leaves";
            public Vector3 positionAmplitude = new Vector3(0.06f, 0.02f, 0.04f);
            public Vector3 rotationAmplitude;
            public float speed = 0.7f;
        }

        [SerializeField] private List<Rule> _rules = new List<Rule>();

        private void Start()
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    foreach (Rule rule in _rules)
                    {
                        if (t.name != rule.objectName || t.GetComponent<AmbientSway>() != null) continue;
                        t.gameObject.AddComponent<AmbientSway>().Configure(rule.positionAmplitude, rule.rotationAmplitude, rule.speed);
                    }
                }
            }
        }
    }
}
