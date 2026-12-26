using UnityEngine;

namespace Pokupka
{
    // Puts pixel dot eyes on the head so they stay readable.
    public class CharacterEyes : MonoBehaviour
    {
        [SerializeField]
        Material m_Material;
        [SerializeField, Tooltip("One eye's position relative to the head bone, in model space. The other eye is mirrored on X.")]
        Vector3 m_EyeOffset = new Vector3(0.105f, 0.175f, 0.21f);
        [SerializeField, Tooltip("How long the eyes stay closed, in seconds")]
        float m_BlinkDuration = 0.12f;
        [SerializeField, Tooltip("Random wait between blinks, min and max seconds")]
        Vector2 m_BlinkInterval = new Vector2(2f, 5f);

        static Mesh s_DotMesh;

        readonly MeshRenderer[] m_Eyes = new MeshRenderer[2];
        float m_NextBlinkTime;
        float m_OpenTime;

        // We need to use Start() here because we don't want our material to be replaced by CharacterVisuals.
        void Start()
        {
            var animator = GetComponentInChildren<Animator>();
            if (m_Material == null || animator == null)
            {
                return;
            }
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null)
            {
                return;
            }
            m_Eyes[0] = CreateEye(animator.transform, head, m_EyeOffset);
            m_Eyes[1] = CreateEye(animator.transform, head, new Vector3(-m_EyeOffset.x, m_EyeOffset.y, m_EyeOffset.z));
            ScheduleBlink();
        }

        void Update()
        {
            if (m_Eyes[0] == null)
            {
                return;
            }
            if (Time.time >= m_NextBlinkTime)
            {
                SetEyesOpen(false);
                m_OpenTime = Time.time + m_BlinkDuration;
                ScheduleBlink();
            }
            else if (Time.time >= m_OpenTime)
            {
                SetEyesOpen(true);
            }
        }

        void ScheduleBlink()
        {
            m_NextBlinkTime = Time.time + m_BlinkDuration + Random.Range(m_BlinkInterval.x, m_BlinkInterval.y);
        }

        void SetEyesOpen(bool open)
        {
            foreach (var eye in m_Eyes)
            {
                eye.enabled = open;
            }
        }

        MeshRenderer CreateEye(Transform model, Transform head, Vector3 offset)
        {
            var eye = new GameObject("Eye");
            eye.layer = head.gameObject.layer;
            eye.transform.SetParent(head, false);
            eye.transform.position = head.position + model.TransformVector(offset);
            eye.AddComponent<MeshFilter>().sharedMesh = GetDotMesh();
            var renderer = eye.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m_Material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        static Mesh GetDotMesh()
        {
            if (s_DotMesh != null)
            {
                return s_DotMesh;
            }
            // The shader moves the corners in screen space, so the vertices only carry which corner they are.
            s_DotMesh = new Mesh
            {
                name = "EyeDot",
                vertices = new Vector3[4],
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                bounds = new Bounds(Vector3.zero, Vector3.one * 0.2f),
            };
            return s_DotMesh;
        }
    }
}
