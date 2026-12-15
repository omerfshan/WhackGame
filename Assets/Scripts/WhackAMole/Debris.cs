using UnityEngine;

namespace WhackAMole
{
    // Little cubes that fly out, shrink and disappear: dirt, stars, confetti.
    public class Debris : MonoBehaviour
    {
        float life, age;
        Vector3 baseScale;

        public static void Burst(Vector3 pos, int count, Color[] colors, float speed, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                var go = WorldBuilder.Prim(PrimitiveType.Cube, "Parca", null, pos + Random.insideUnitSphere * 0.15f,
                    Vector3.one * size * Random.Range(0.7f, 1.3f), colors[Random.Range(0, colors.Length)],
                    Random.rotation.eulerAngles, keepCollider: true, shadows: false);
                var rb = go.AddComponent<Rigidbody>();
                var dir = Vector3.up * Random.Range(0.6f, 1f) + Vector3.ProjectOnPlane(Random.insideUnitSphere, Vector3.up) * 0.9f;
                rb.linearVelocity = dir.normalized * speed * Random.Range(0.6f, 1.1f);
                rb.angularVelocity = Random.insideUnitSphere * 15f;
                var d = go.AddComponent<Debris>();
                d.life = life * Random.Range(0.8f, 1.2f);
            }
        }

        void Start() => baseScale = transform.localScale;

        void Update()
        {
            age += Time.deltaTime;
            float k = age / life;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = baseScale * (1f - Ease.InCubic(k));
        }
    }
}
