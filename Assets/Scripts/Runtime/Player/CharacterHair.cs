using UnityEngine;

namespace Pokupka
{
    // Puts a hair prefab on the head. Any hair works as long as its origin is the head bone.
    public class CharacterHair : MonoBehaviour
    {
        [SerializeField]
        GameObject m_HairPrefab;

        GameObject m_Hair;

        // We need to use Start() here because we don't want our material to be replaced by CharacterVisuals.
        void Start()
        {
            SetHair(m_HairPrefab);
        }

        // Swaps the current hair for another one, null = bald.
        public void SetHair(GameObject hairPrefab)
        {
            if (m_Hair != null)
            {
                Destroy(m_Hair);
                m_Hair = null;
            }
            var animator = GetComponentInChildren<Animator>();
            Transform head = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (hairPrefab == null || head == null)
            {
                return;
            }
            m_Hair = Instantiate(hairPrefab, head, false);
            foreach (Transform child in m_Hair.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = head.gameObject.layer;
            }
        }
    }
}
