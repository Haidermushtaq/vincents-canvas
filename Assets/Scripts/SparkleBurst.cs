using UnityEngine;

// Tiny gold and white sparks that fly out and fade when a piece locks.
// Placeholder until Fariha's particle effect replaces it.
public class SparkleBurst : MonoBehaviour
{
    const int Count = 12;
    const float Life = 0.5f;

    Transform[] bits;
    SpriteRenderer[] rends;
    Vector3[] velocity;
    float[] startSize;
    float age;

    public void Play(float radius, int sortingOrder)
    {
        bits = new Transform[Count];
        rends = new SpriteRenderer[Count];
        velocity = new Vector3[Count];
        startSize = new float[Count];

        for (int i = 0; i < Count; i++)
        {
            float angle = i / (float)Count * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Color color = i % 2 == 0 ? new Color(1f, 0.85f, 0.3f, 1f) : Color.white;
            float size = Random.Range(0.06f, 0.12f) * Mathf.Max(1f, radius);

            var sr = FxUtil.MakeQuad("Spark", transform, dir * radius * 0.3f, Vector2.one * size, color, sortingOrder);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            bits[i] = sr.transform;
            rends[i] = sr;
            velocity[i] = dir * Random.Range(1.2f, 2.4f) * radius;
            startSize[i] = size;
        }
    }

    void Update()
    {
        if (bits == null) return;

        age += Time.deltaTime;
        float t = age / Life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        float drag = Mathf.Clamp01(1f - 3f * Time.deltaTime);
        for (int i = 0; i < Count; i++)
        {
            bits[i].localPosition += velocity[i] * Time.deltaTime;
            velocity[i] *= drag;
            float s = startSize[i] * (1f - t);
            bits[i].localScale = new Vector3(s, s, 1f);
            var c = rends[i].color;
            c.a = 1f - t;
            rends[i].color = c;
        }
    }
}
