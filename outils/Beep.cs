using UnityEngine;
public static class Beep { public static string Go() {
  AkUnitySoundEngine.WakeupFromSuspend();
  var g = GameObject.Find("StudioSync") ?? new GameObject("StudioSync");
  uint id = AkUnitySoundEngine.PostEvent("Button_Hover", g);
  uint id2 = AkUnitySoundEngine.PostEvent("Combat_Start", g);
  return $"posted {id} {id2} init={AkUnitySoundEngine.IsInitialized()} focus={Application.isFocused} runInBg={Application.runInBackground}"; } }
