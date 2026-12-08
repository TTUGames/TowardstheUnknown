public static class Vol { public static string Show() {
  float v; int t;
  string s = "";
  foreach (var name in new[]{"MasterVolume","MusicVolume","SFXVolume","UIVolume","AmbienceVolume","Edition"}) {
    var r = AkUnitySoundEngine.GetRTPCValue(name, null, 0, out v, ref (t = 1)); s += $"{name}={v}({r}) "; }
  return s; } }
