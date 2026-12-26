using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pokupka
{
    // Owner sends the clicked point, server validates it and walks straight there with a CharacterController.
    // The owner predicts the same walk right away, pulled toward the server position (for lag).
    [RequireComponent(typeof(CharacterController), typeof(PlayerNetworkTransform))]
    public class PlayerMovement : NetworkBehaviour
    {
        [SerializeField]
        float m_MoveSpeed = 6f;
        [SerializeField, Tooltip("Max distance from the origin on X or Z")]
        float m_WorldHalfSize = 60f;
        [SerializeField, Tooltip("Resend interval while right-click is held")]
        float m_HeldResendInterval = 0.1f;
        [SerializeField]
        float m_Gravity = 25f;
        [SerializeField]
        string m_GroundLayer = "Ground";
        [SerializeField]
        string m_CharacterLayer = "Characters";

        const float k_StuckTimeout = 0.4f;
        const float k_ArriveDistance = 0.05f;
        const float k_CorrectionSharpness = 8f;
        const float k_SnapDistance = 3f;
        const float k_CorrectionTolerance = 0.25f;

        CharacterController m_Controller;
        PlayerNetworkTransform m_NetworkTransform;
        ClickSpark m_ClickSpark;
        int m_GroundMask;
        int m_ClickMask;

        Vector3? m_Goal;
        float m_NextResendTime;
        float m_VerticalSpeed;
        float m_StuckTime;
        float m_LastWalkTime;

        bool IsPredicting => IsOwner && !IsServer;

        void Awake()
        {
            m_Controller = GetComponent<CharacterController>();
            m_NetworkTransform = GetComponent<PlayerNetworkTransform>();
            m_ClickSpark = GetComponent<ClickSpark>();
            m_GroundMask = LayerMask.GetMask(m_GroundLayer);
            m_ClickMask = ~LayerMask.GetMask(m_CharacterLayer, "UI", "Ignore Raycast");
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Teleport(new Vector3(Random.Range(-3f, 3f), 1f, Random.Range(-3f, 3f)));
            }
            if (IsPredicting)
            {
                m_NetworkTransform.KeepLocalTransform = true;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_NetworkTransform.KeepLocalTransform = false;
        }

        public void Teleport(Vector3 position)
        {
            m_Controller.enabled = false;
            transform.position = position;
            m_Controller.enabled = true;
        }

        void Update()
        {
            if (IsOwner)
            {
                ReadInput();
            }
            if (IsServer)
            {
                Simulate();
            }
            else if (IsPredicting)
            {
                Simulate();
                Reconcile();
            }
        }

        void ReadInput()
        {
            var mouse = Mouse.current;
            var camera = Camera.main;
            if (mouse == null || camera == null)
            {
                return;
            }

            bool clicked = mouse.rightButton.wasPressedThisFrame;
            bool heldAndDue = mouse.rightButton.isPressed && Time.time >= m_NextResendTime;
            if (!clicked && !heldAndDue)
            {
                return;
            }

            // Only ground is hit, so clicks pass through walls and props to the floor behind them.
            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 500f, m_GroundMask, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            m_NextResendTime = Time.time + m_HeldResendInterval;
            RequestMoveServerRpc(hit.point);
            if (IsPredicting && IsValidDestination(hit.point))
            {
                SetGoal(hit.point);
            }
            if (clicked && m_ClickSpark != null)
            {
                m_ClickSpark.Play(hit.point);
            }
        }

        [ServerRpc]
        void RequestMoveServerRpc(Vector3 destination)
        {
            if (!IsValidDestination(destination))
            {
                return;
            }
            SetGoal(destination);
        }

        void SetGoal(Vector3 destination)
        {
            m_Goal = destination;
            m_StuckTime = 0f;
        }

        bool IsValidDestination(Vector3 destination)
        {
            bool isFinite = float.IsFinite(destination.x) && float.IsFinite(destination.y) && float.IsFinite(destination.z);
            if (!isFinite || Mathf.Abs(destination.x) > m_WorldHalfSize || Mathf.Abs(destination.z) > m_WorldHalfSize)
            {
                return false;
            }
            // The point has to be on walkable ground, not on top of a wall or prop.
            var from = new Vector3(destination.x, destination.y + 0.5f, destination.z);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 1f, m_ClickMask, QueryTriggerInteraction.Ignore)
                && ((1 << hit.collider.gameObject.layer) & m_GroundMask) != 0;
        }

        void Simulate()
        {
            float deltaTime = Time.deltaTime;
            Vector3 walk = Vector3.zero;
            if (m_Goal.HasValue)
            {
                Vector3 toGoal = m_Goal.Value - transform.position;
                toGoal.y = 0f;
                float distance = toGoal.magnitude;
                if (distance < k_ArriveDistance)
                {
                    m_Goal = null;
                }
                else
                {
                    transform.rotation = Quaternion.LookRotation(toGoal);
                    walk = toGoal / distance * Mathf.Min(m_MoveSpeed * deltaTime, distance);
                }
            }

            m_VerticalSpeed = m_Controller.isGrounded ? -1f : m_VerticalSpeed - m_Gravity * deltaTime;

            Vector3 before = transform.position;
            m_Controller.Move(walk + Vector3.up * (m_VerticalSpeed * deltaTime));

            if (walk.sqrMagnitude > 0f)
            {
                m_LastWalkTime = Time.time;
                Vector3 moved = transform.position - before;
                moved.y = 0f;
                // Sliding along a wall still counts as progress; only near-zero movement is stuck.
                m_StuckTime = moved.magnitude < walk.magnitude * 0.05f ? m_StuckTime + deltaTime : 0f;
                if (m_StuckTime > k_StuckTimeout)
                {
                    m_Goal = null;
                }
            }
        }

        void Reconcile()
        {
            if (!m_NetworkTransform.HasServerPosition)
            {
                return;
            }

            // While walking, the server trails behind so difference is expected.
            var config = NetworkManager.NetworkConfig;
            float latency = config.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId) / 1000f + 2f / config.TickRate;
            bool recentlyWalked = Time.time - m_LastWalkTime < latency + 0.1f;
            float allowed = recentlyWalked ? m_MoveSpeed * latency + k_CorrectionTolerance : 0f;

            Vector3 error = m_NetworkTransform.ServerPosition - transform.position;
            float excess = error.magnitude - allowed;
            if (excess <= 0f)
            {
                return;
            }
            if (excess > k_SnapDistance)
            {
                m_Goal = null;
                Teleport(m_NetworkTransform.ServerPosition);
                return;
            }
            float t = 1f - Mathf.Exp(-k_CorrectionSharpness * Time.deltaTime);
            m_Controller.Move(error.normalized * (excess * t));
        }
    }
}
