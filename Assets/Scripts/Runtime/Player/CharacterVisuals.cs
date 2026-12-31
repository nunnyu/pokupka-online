using UnityEngine;

namespace Pokupka
{
    // Puts the whole player on the character layer and gives its renderers the character material.
    public class CharacterVisuals : MonoBehaviour
    {
        [SerializeField]
        Transform m_Visuals;
        [SerializeField]
        Material m_Material;
        [SerializeField]
        string m_Layer = "Characters";

        void Awake()
        {
            Debug.Assert(m_Material != null, "Character material is missing", this);
            int layer = LayerMask.NameToLayer(m_Layer);
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }
            foreach (var renderer in m_Visuals.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = m_Material;
                }
                renderer.sharedMaterials = materials;
            }
        }
    }
}
