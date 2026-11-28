#!/bin/bash
# Imports the new and changed files, recompiles the scripts in the open editor and prints the status and the errors.
# Exit code: 0 compiled, 1 compilation failed, 2 editor not reachable.
cd "$(git rev-parse --show-toplevel)" || exit 2
if ! unity --json command editor status >/dev/null 2>&1; then
  echo "The Unity editor is not reachable: open the project in Unity (com.unity.pipeline listens on port 7800)." >&2
  exit 2
fi
# A refresh imports the new files; it can start the compilation by itself
unity command script eval --code "UnityEditor.AssetDatabase.Refresh(); return 1;" >/dev/null 2>&1
# A sheet's :root variables changed by an edit aren't seen until it is reimported for good: the sheets changed since the last commit are
sheets=$(git status --porcelain -- 'Assets/UI/*.uss' 'Assets/UI/*.tss' | awk '{print $NF}' | python3 -c 'import sys, json; print(json.dumps([l.strip() for l in sys.stdin if l.strip()]))')
if [ "$sheets" != "[]" ]; then
  unity command script eval --code "foreach (var path in new[] { $(echo "$sheets" | python3 -c 'import sys, json; print(", ".join(json.dumps(p) for p in json.load(sys.stdin)))') }) UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate); return 1;" >/dev/null 2>&1
fi
unity command script recompile >/dev/null 2>&1
sleep 3
for _ in $(seq 1 150); do
  status=$(unity --json command script recompile_status 2>/dev/null | python3 -c '
import json, sys
try:
    result = json.load(sys.stdin)
    # The CLI before 1.0 wrapped the result in data.result; com.unity.pipeline before 0.8 returned it as a JSON string
    if "data" in result: result = result["data"]["result"]
    if isinstance(result, str): result = json.loads(result)
except Exception:
    sys.exit(0)
if result.get("status") in ("completed", "up_to_date"):
    print(result["status"] + (" FAILED" if result.get("failed") else ""))
    for error in result.get("errors", []): print(error)
')
  [ -n "$status" ] && break
  sleep 2
done
echo "${status:-timed out waiting for the compilation}"
# recompile_status can report a failure without its errors (vendored assemblies, an alpha): read them from the console then
if [ "$status" = "completed FAILED" ] || [ "$status" = "up_to_date FAILED" ]; then
  unity --json command script eval --code 'var t = System.Type.GetType("UnityEditor.LogEntries,UnityEditor"); var et = System.Type.GetType("UnityEditor.LogEntry,UnityEditor"); var e = System.Activator.CreateInstance(et); var seen = new System.Collections.Generic.HashSet<string>(); var sb = new System.Text.StringBuilder(); int n = (int)t.GetMethod("StartGettingEntries").Invoke(null, null); for (int i = 0; i < n; i++) { t.GetMethod("GetEntryInternal").Invoke(null, new object[] { i, e }); var line = ((string)et.GetField("message").GetValue(e)).Split((char)10)[0]; if (line.Contains(": error CS") && seen.Add(line)) sb.Append(line).Append((char)10); } t.GetMethod("EndGettingEntries").Invoke(null, null); return sb.ToString();' 2>/dev/null | python3 -c '
import json, sys
try:
    result = json.load(sys.stdin)["data"]["result"]
except Exception:
    sys.exit(0)
print(str(result).strip())
'
fi
if unity --json command console status 2>/dev/null | grep -Eq '"compilationFailed": ?true'; then exit 1; fi
