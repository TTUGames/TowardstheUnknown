using System.Linq;
using System.Reflection;
using UnityEngine;
public static class QMove2
{
    static Tile target;
    public static string Go(int index)
    {
        PlayerTurn player = GameScene.Player;
        player.Move();
        var reach = Object.FindObjectsByType<Tile>().Where(t => t.Selection == Tile.SelectionType.MOVEMENT && t.GetEntity() == null)
            .OrderBy(t => -Vector3.Distance(t.transform.position, player.transform.position)).ToList();
        if (reach.Count == 0) return "no movement tile";
        target = reach[reach.Count * 4 / 5];
        player.Aim(index);
        Artifact artifact = player.playerAttack.currentArtifact;
        Tile tile = Object.FindObjectsByType<Tile>().FirstOrDefault(t => t.Selection == Tile.SelectionType.ATTACK && artifact.CanTarget(t));
        if (tile == null) return "no target for " + artifact.ID;
        player.playerAttack.Attack(tile);
        var field = typeof(BoardPointer).GetField("UnselectableTileClicked", BindingFlags.NonPublic | BindingFlags.Static);
        (field.GetValue(null) as System.Action<Tile>)?.Invoke(target);
        return $"cast {artifact.ID}, casting={player.playerAttack.IsCasting}, queued move to {target.transform.position} marked={target.IsMovePreview} energy={player.Stats.CurrentHealth}";
    }
    public static string Where() => $"player at {GameScene.Player.transform.position} target {target?.transform.position} casting={GameScene.Player.playerAttack.IsCasting}";
}
