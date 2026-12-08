"""PreToolUse hook on Bash: blocks a commit that changes the Wwise project (a .wwu) without its Mac and Windows banks
(GeneratedSoundBanks/{Mac,Windows}/Main.bnk) regenerated after it: a stale bank logs "Event ID not found" and leaves the new
sounds mute (docs/tech/audio.md). Bypass for a .wwu change the banks don't hold (layout, notes): WWISE_BANKS_OK=1.

Reads the hook input (JSON) on stdin. Exit 2 blocks the command and shows the report to Claude.
"""
import json
import os
import re
import subprocess
import sys

command = json.load(sys.stdin).get('tool_input', {}).get('command', '')
# A commit run by the command (not the words inside a message, an echo or a gh body, nor commit-tree)
if not re.search(r'(?:^|[;&|(]\s*)(?:\w+=\S*\s+)*git\s+(?:-C\s+\S+\s+)?commit(?![-\w])', command, re.M):
    sys.exit(0)
if re.search(r'(?:^|[;&|(]\s*)(?:\w+=\S*\s+)*WWISE_BANKS_OK=1\s', command, re.M):
    sys.exit(0)

root = subprocess.check_output(['git', 'rev-parse', '--show-toplevel'], text=True).strip()
project = 'TowardstheUnknown_WwiseProject/'
banks = [project + f'GeneratedSoundBanks/{platform}/Main.bnk' for platform in ('Mac', 'Windows')]
# A command staging files itself (add then commit, commit -a) is judged on the working tree against HEAD
stages = re.search(r'\bgit\s+add\b|\bcommit\b[^&|;]*\s-(a|am|[a-z]*a[a-z]*)\b', command)
changed = subprocess.run(['git', 'diff', '--name-only'] + (['HEAD'] if stages else ['--cached']), cwd=root, capture_output=True, text=True).stdout.splitlines()
if stages:
    changed += subprocess.run(['git', 'ls-files', '--others', '--exclude-standard'], cwd=root, capture_output=True, text=True).stdout.splitlines()
units = [path for path in changed if path.startswith(project) and path.endswith('.wwu') and os.path.exists(os.path.join(root, path))]
if not units:
    sys.exit(0)

# Both banks written after the last work unit changed (a bank regenerated the same isn't in the diff)
newest = max(os.path.getmtime(os.path.join(root, path)) for path in units)
stale = [bank for bank in banks if os.path.getmtime(os.path.join(root, bank)) < newest]
if stale:
    print('The commit changes the Wwise project (' + ', '.join(os.path.basename(unit) for unit in units) + ') without regenerating '
          + ', '.join(stale) + ' after it: the game would play the old bank, the new sounds mute ("Event ID not found").\n'
          "Generate the soundbanks (wwise-events skill, WAAPI) and commit both Main.bnk; for a .wwu change the banks don't hold "
          '(layout, notes), prefix the command with WWISE_BANKS_OK=1.', file=sys.stderr)
    sys.exit(2)
