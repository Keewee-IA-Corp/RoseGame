using UnityEngine;

/// <summary>
/// Faisceau de lumière factice (compatible WebGL) : un quad additif aligné sur la direction du soleil,
/// qui pivote autour de son axe pour toujours faire face à la caméra, et dont l'intensité ondule doucement.
/// Le quad va de y = 0 (sol) à y = 1 (vers le soleil) en espace local.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class GodRay : MonoBehaviour
{
    public Vector3 axis = Vector3.up;      // direction monde, du sol vers le soleil
    public float baseAlpha = 0.16f;
    public float flicker = 0.35f;
    public float flickerSpeed = 0.35f;
    public Color color = new Color(1f, 0.93f, 0.72f);

    MeshRenderer _r;
    MaterialPropertyBlock _mpb;
    float _seed;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        _r = GetComponent<MeshRenderer>();
        _mpb = new MaterialPropertyBlock();
        _seed = Random.value * 100f;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 a = axis.normalized;
            Vector3 toCam = cam.transform.position - transform.position;
            Vector3 n = Vector3.ProjectOnPlane(toCam, a);
            if (n.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(-n.normalized, a);
        }
        float k = 1f + flicker * (Mathf.PerlinNoise(_seed, Time.time * flickerSpeed) - 0.5f) * 2f;
        _mpb.SetColor(BaseColorId, new Color(color.r, color.g, color.b, baseAlpha * k));
        _r.SetPropertyBlock(_mpb);
    }
}
