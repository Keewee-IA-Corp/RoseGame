using UnityEngine;

/// <summary>Anime l'eau en faisant défiler sa carte de normales (léger, compatible WebGL).</summary>
[RequireComponent(typeof(Renderer))]
public class WaterSurface : MonoBehaviour
{
    public Vector2 scrollSpeed = new Vector2(0.012f, 0.007f);
    Material _mat;
    Vector2 _offset;

    void Awake() => _mat = GetComponent<Renderer>().material; // instance : l'asset n'est pas modifié

    void Update()
    {
        _offset += scrollSpeed * Time.deltaTime;
        _offset.x %= 1f; _offset.y %= 1f;
        _mat.SetTextureOffset("_BaseMap", _offset);
    }
}
