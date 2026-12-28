using UnityEngine;

namespace Pokupka
{
    // Color slider for a hair prefab, updates live in the editor too.
    [ExecuteAlways]
    public class HairColor : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField, ColorUsage(false)]
        Color m_Color = new Color(0.56f, 0.36f, 0.27f);

        void OnEnable()
        {
            Apply();
        }

        void OnValidate()
        {
            Apply();
        }

        public void SetColor(Color color)
        {
            m_Color = color;
            Apply();
        }

        // A property block only colors this one hair, not everything that shares the material.
        void Apply()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(k_BaseColor, m_Color);
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
