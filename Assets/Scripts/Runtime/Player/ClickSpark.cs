using UnityEngine;

namespace Pokupka
{
    // Small sparkle on the ground where the local player clicked to move.
    public class ClickSpark : MonoBehaviour
    {
        [SerializeField]
        Transform m_SparkPrefab;
        [SerializeField]
        float m_Size = 0.9f;
        [SerializeField]
        float m_Lifetime = 0.35f;

        Transform m_Spark;
        float m_Age = -1f;

        public void Play(Vector3 position)
        {
            if (m_SparkPrefab == null)
            {
                return;
            }
            if (m_Spark == null)
            {
                m_Spark = Instantiate(m_SparkPrefab);
            }
            m_Spark.position = position + Vector3.up * 0.02f;
            m_Spark.gameObject.SetActive(true);
            m_Age = 0f;
            Update();
        }

        void Update()
        {
            if (m_Age < 0f || m_Spark == null)
            {
                return;
            }

            float t = m_Age / m_Lifetime;
            m_Age += Time.deltaTime;
            if (t >= 1f)
            {
                m_Spark.gameObject.SetActive(false);
                m_Age = -1f;
                return;
            }
            m_Spark.localScale = Vector3.one * m_Size * Mathf.Sqrt(Mathf.Sin(t * Mathf.PI));
            m_Spark.rotation = Quaternion.Euler(0f, t * 90f, 0f);
        }

        void OnDestroy()
        {
            if (m_Spark != null)
            {
                Destroy(m_Spark.gameObject);
            }
        }
    }
}
