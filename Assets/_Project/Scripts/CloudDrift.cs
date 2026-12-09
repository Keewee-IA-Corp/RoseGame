using UnityEngine;

/// <summary>Fait dériver lentement les nuages et les ramène de l'autre côté du ciel.</summary>
public class CloudDrift : MonoBehaviour
{
    public Vector3 wind = new Vector3(1.2f, 0f, 0.4f);
    public float wrapRadius = 220f;

    void Update()
    {
        Vector3 p = transform.position + wind * Time.deltaTime;
        Vector2 flat = new Vector2(p.x, p.z);
        if (flat.magnitude > wrapRadius)
        {
            flat = -flat.normalized * (wrapRadius - 1f);
            p.x = flat.x; p.z = flat.y;
        }
        transform.position = p;
    }
}
