using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pokupka
{
    // Drives the character animator from how fast the player is actually moving.
    // G dances until G is pressed again or the player walks.
    public class PlayerAnimation : NetworkBehaviour
    {
        [SerializeField, Tooltip("Movement speed at which the walk animation plays at normal speed")]
        float m_WalkAnimationSpeed = 1.8f;
        [SerializeField]
        float m_Smoothing = 12f;

        static readonly int k_Speed = Animator.StringToHash("Speed");
        static readonly int k_WalkAnimationSpeed = Animator.StringToHash("WalkAnimSpeed");
        static readonly int k_IsDancing = Animator.StringToHash("IsDancing");

        const float k_WalkingSpeed = 0.2f;

        // The owner sets this and everyone else sees it, even players who join mid-dance.
        readonly NetworkVariable<bool> m_IsDancing = new NetworkVariable<bool>(writePerm: NetworkVariableWritePermission.Owner);

        Animator m_Animator;
        Vector3 m_LastPosition;
        float m_Speed;

        void Awake()
        {
            m_Animator = GetComponentInChildren<Animator>();
            m_LastPosition = transform.position;
        }

        void Update()
        {
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            Vector3 delta = transform.position - m_LastPosition;
            delta.y = 0f;
            m_LastPosition = transform.position;

            float t = 1f - Mathf.Exp(-m_Smoothing * Time.deltaTime);
            m_Speed = Mathf.Lerp(m_Speed, delta.magnitude / Time.deltaTime, t);
            m_Animator.SetFloat(k_Speed, m_Speed);
            m_Animator.SetFloat(k_WalkAnimationSpeed, Mathf.Clamp(m_Speed / m_WalkAnimationSpeed, 0.5f, 3f));

            if (IsOwner)
            {
                UpdateDance();
            }
            m_Animator.SetBool(k_IsDancing, m_IsDancing.Value);
        }

        void UpdateDance()
        {
            var keyboard = Keyboard.current;
            if (m_Speed > k_WalkingSpeed)
            {
                m_IsDancing.Value = false;
            }
            else if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
            {
                m_IsDancing.Value = !m_IsDancing.Value;
            }
        }
    }
}
