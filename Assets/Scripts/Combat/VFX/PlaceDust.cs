using UnityEngine;

/// <summary>
/// The color of the dust the ground gives off, by the place of the room (<see cref="RoomPlace"/>, Drareg's garden whatever
/// it is): grey rock dust in the caves, powder snow on the cliffs, a mossy dust in the garden. One asset, so that a color
/// changes for every effect using it (<see cref="PlaceDustTint"/>)
/// </summary>
[CreateAssetMenu(fileName = "PlaceDust", menuName = "TTU/Place Dust")]
public class PlaceDust : ScriptableObject
{
    [SerializeField, Tooltip("In the caves: rock dust")] private Color cave = new(0.78f, 0.77f, 0.76f);
    [SerializeField, Tooltip("On the cliffs, under the open sky: powder snow")] private Color cliff = new(0.9f, 0.93f, 0.98f);
    [SerializeField, Tooltip("In Drareg's garden (antechamber, boss room): moss and pollen")] private Color garden = new(0.66f, 0.7f, 0.52f);

    /// <summary>
    /// The dust's color in a room
    /// </summary>
    public Color Of(Room room) => room.type.IsGarden() ? garden : room.place == RoomPlace.CLIFF ? cliff : cave;
}
