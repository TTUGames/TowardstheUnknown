public static class Aim { public static string Go(int i) { GameScene.Player.Move(); GameScene.Player.Aim(i); return "aiming " + GameScene.Player.playerAttack.currentArtifact?.ID; } }
