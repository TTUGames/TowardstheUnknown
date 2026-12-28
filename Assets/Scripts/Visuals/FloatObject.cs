using UnityEngine;
using Laconiq.Settings;

/// <summary>
/// A piece of scenery bobbing up and down (Drareg's garden). Each starts its swing at a phase drawn from its place, so that
/// the pieces of a room don't rise and fall together; still with the ReducedMotion setting. Purely visual
/// </summary>
public class FloatObject : MonoBehaviour
{
    [SerializeField] private float floatStrength = 1;
    [SerializeField] private float floatSpeed = 1;

    private Vector3 startPos;
    private float phase;

    void Start()
    {
        startPos = transform.position;
        // A fixed phase per place: the same each time the room shows
        phase = Mathf.Repeat(startPos.x * 1.7f + startPos.z * 2.3f + startPos.y * 0.9f, 2 * Mathf.PI);
    }

    void Update()
    {
        float height = ComfortSettings.ReducedMotion ? 0 : Mathf.Sin(Time.time * floatSpeed + phase) * floatStrength;
        transform.position = startPos + new Vector3(0, height, 0);
    }
}
