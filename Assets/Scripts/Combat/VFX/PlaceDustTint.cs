using UnityEngine;

/// <summary>
/// Gives a particle system the dust color of the room it plays in (<see cref="PlaceDust"/>), each time it is enabled: the
/// dust of the attacks' ground marks. The particles start between the color and a darker shade of it, at the alpha the
/// system was authored with. Anniversary only: it sits on the Anniversary's attack VFX, the Classic plays its own prefabs
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class PlaceDustTint : MonoBehaviour
{
    [SerializeField, Tooltip("The dust's color by place")] private PlaceDust colors;
    [SerializeField, Range(0, 1), Tooltip("The darkest particles, as a share of the color")] private float darkest = 0.8f;

    private ParticleSystem dust;
    private float alpha;

    private void Awake()
    {
        dust = GetComponent<ParticleSystem>();
        alpha = dust.main.startColor.colorMax.a;
    }

    private void OnEnable()
    {
        Room room = GameScene.Map != null ? GameScene.Map.CurrentRoom : null;
        if (room == null || colors == null) return;
        Color color = colors.Of(room);
        color.a = alpha;
        var main = dust.main;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(color.r * darkest, color.g * darkest, color.b * darkest, alpha), color);
    }
}
