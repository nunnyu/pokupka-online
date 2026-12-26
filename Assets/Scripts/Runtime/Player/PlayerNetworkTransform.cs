using Unity.Netcode.Components;
using UnityEngine;

namespace Pokupka
{
    // Server-authoritative transform that can leave the owner's predicted transform alone and just report where the server has it.
    public class PlayerNetworkTransform : NetworkTransform
    {
        Vector3 m_ServerPosition;

        public bool HasServerPosition { get; private set; }
        public Vector3 ServerPosition => m_ServerPosition;
        public bool KeepLocalTransform { get; set; }

        protected override void OnNetworkTransformStateUpdated(ref NetworkTransformState oldState, ref NetworkTransformState newState)
        {
            base.OnNetworkTransformStateUpdated(ref oldState, ref newState);
            if (!newState.HasPositionChange)
            {
                return;
            }
            // Only the axes that changed are sent.
            Vector3 position = newState.GetPosition();
            if (!HasServerPosition)
            {
                m_ServerPosition = transform.position;
            }
            if (newState.HasPositionX)
            {
                m_ServerPosition.x = position.x;
            }
            if (newState.HasPositionY)
            {
                m_ServerPosition.y = position.y;
            }
            if (newState.HasPositionZ)
            {
                m_ServerPosition.z = position.z;
            }
            HasServerPosition = true;
        }

        public override void OnUpdate()
        {
            if (!KeepLocalTransform)
            {
                base.OnUpdate();
                return;
            }
            transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
            base.OnUpdate();
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
