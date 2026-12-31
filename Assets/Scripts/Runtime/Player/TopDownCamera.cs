using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pokupka
{
    // Follows the local player from a fixed angle. Z and X turn the view in 45 degree steps.
    public class TopDownCamera : MonoBehaviour
    {
        [SerializeField]
        Vector3 m_Offset = new Vector3(0f, 14f, -10f);
        [SerializeField]
        float m_FollowSharpness = 10f;
        [SerializeField]
        float m_TurnSharpness = 12f;
        [SerializeField]
        float m_TurnStep = 45f;

        Transform m_Target;
        Vector3 m_Focus;
        int m_TurnIndex;
        float m_Yaw;

        public Transform Target => m_Target;

        void Start()
        {
            transform.rotation = Quaternion.LookRotation(-m_Offset);
        }

        void LateUpdate()
        {
            if (m_Target == null)
            {
                m_Target = FindLocalPlayer();
                if (m_Target == null)
                {
                    return;
                }
                m_Focus = m_Target.position;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.zKey.wasPressedThisFrame)
                {
                    m_TurnIndex--;
                }
                if (keyboard.xKey.wasPressedThisFrame)
                {
                    m_TurnIndex++;
                }
            }

            m_Yaw = Mathf.Lerp(m_Yaw, m_TurnIndex * m_TurnStep, 1f - Mathf.Exp(-m_TurnSharpness * Time.deltaTime));
            m_Focus = Vector3.Lerp(m_Focus, m_Target.position, 1f - Mathf.Exp(-m_FollowSharpness * Time.deltaTime));

            Vector3 offset = Quaternion.Euler(0f, m_Yaw, 0f) * m_Offset;
            transform.SetPositionAndRotation(m_Focus + offset, Quaternion.LookRotation(-offset));
        }

        static Transform FindLocalPlayer()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null || !networkManager.IsClient || networkManager.LocalClient == null)
            {
                return null;
            }
            var playerObject = networkManager.LocalClient.PlayerObject;
            return playerObject != null ? playerObject.transform : null;
        }
    }
}
