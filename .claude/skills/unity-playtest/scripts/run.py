"""Runs a static method of a C# script in the open editor (unity command script run) and prints its result.
   python3 run.py <file.cs> <Class.Method>                  no arguments
   python3 run.py <file.cs> <Class.Method> '<json array>'   one argument starting with [ : the method's arguments as they are
   python3 run.py <file.cs> <Class.Method> <json> <json>... each argument one JSON value ("\"text\"", 0, true)
   <unity --json command ...> | python3 run.py -            prints the result of any other CLI command read on stdin
On failure prints ERROR: with the error, its details and the compile errors, and exits 1. Every tool script of .claude runs
its probes through it (playtest.sh, room.sh, record_shaders.sh, the attack-inspect and sound-brief scripts)."""
import json, subprocess, sys


def unwrap(answer):
    """The result of a CLI answer: the CLI before 1.0 wrapped it in data.result, and com.unity.pipeline before 0.8
    returned it as a JSON string; since then the answer is the result itself"""
    if isinstance(answer, dict) and isinstance(answer.get('data'), dict):
        answer = answer['data'].get('result')
    if isinstance(answer, str) and answer.lstrip()[:1] in ('{', '['):
        try:
            answer = json.loads(answer)
        except ValueError:
            pass
    return answer


if __name__ == '__main__':
    if len(sys.argv) < 2 or sys.argv[1] != '-' and len(sys.argv) < 3:
        sys.exit(__doc__)
    if sys.argv[1] == '-':
        out = sys.stdin.read()
    else:
        cmd = ['unity', '--json', 'command', 'script', 'run', '--file', sys.argv[1], '--entry', sys.argv[2]]
        values = sys.argv[3:]
        if len(values) == 1 and values[0].lstrip().startswith('['):
            cmd += ['--args', values[0]]
        elif values:
            cmd += ['--args', json.dumps([json.loads(v) for v in values])]
        out = subprocess.run(cmd, capture_output=True, text=True, encoding='utf-8').stdout
    try:
        d = json.loads(out)
    except ValueError:
        print(out)
        sys.exit(1)
    failed = False
    r = unwrap(d)
    # A script that doesn't compile answers a null result with its diagnostics, without success since com.unity.pipeline 1.0
    broken = isinstance(r, dict) and r.get('result') is None and any(
        x.get('severity') == 'error' for x in r.get('diagnostics') or [])
    if isinstance(r, dict) and (r.get('success') is False or broken):
        failed = True
        print('ERROR:', r.get('error'), (r.get('errorDetails') or '')[:400],
              [x['message'] for x in r.get('diagnostics', []) if x.get('severity') == 'error'])
    elif isinstance(r, dict) and 'result' in r:
        print(r.get('result'))
    elif isinstance(r, (dict, list)):
        print(json.dumps(r))
    elif r is not None:
        print(r)
    for e in (d.get('errors', []) if isinstance(d, dict) and 'data' in d else []) or []:
        failed = True
        print('ERROR:', e.get('message', e) if isinstance(e, dict) else e)
    sys.exit(1 if failed else 0)
