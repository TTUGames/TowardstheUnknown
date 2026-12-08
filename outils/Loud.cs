public static class Loud { public static string On() { GameSettings.Set(GameSetting.MasterVolume, 80); return "master " + GameSettings.Get(GameSetting.MasterVolume); } }
