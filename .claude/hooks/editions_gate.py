"""PreToolUse hook on Bash: blocks a `git commit` that leaves an edition reference broken (an EditionOnly or ClassicSkin
entry lost: coverage.py of classic-restore). No bypass.

The docs half of the old docs gate (a commit whose changes concern docs it does not update) is the workflow plugin's
hook now, on through `"gate": true` in the `docs` section of .claude/toolkit.json (bypass: DOCS_REVIEWED=1).

Reads the hook input (JSON) on stdin. Exit 2 blocks the command and shows the report to Claude.
"""
import json
import os
import re
import subprocess
import sys

command = json.load(sys.stdin).get('tool_input', {}).get('command', '')
# A git commit run by the command (not the words inside a message, an echo or a gh body, nor git commit-tree)
if not re.search(r'(?:^|[;&|(]\s*)(?:\w+=\S*\s+)*git\s+(?:-C\s+\S+\s+)?commit(?![-\w])', command, re.M):
    sys.exit(0)

root = subprocess.check_output(['git', 'rev-parse', '--show-toplevel'], text=True).strip()
# A lost EditionOnly or ClassicSkin entry shows the Anniversary's look in the Classic without any error: never committed
coverage = os.path.join(root, '.claude', 'skills', 'classic-restore', 'scripts', 'coverage.py')
# Only an asset change can lose one: a commit of docs or tools skips it
# A command staging files itself (git add ... && git commit, commit -a) is judged on the working tree against HEAD
stages = re.search(r'\bgit\s+add\b|\bcommit\b[^&|;]*\s-(a|am|[a-z]*a[a-z]*)\b', command)
changed = subprocess.run(['git', 'diff', '--name-only'] + (['HEAD'] if stages else ['--cached']), cwd=root, capture_output=True, text=True).stdout.splitlines()
if stages:
    changed += subprocess.run(['git', 'ls-files', '--others', '--exclude-standard'], cwd=root, capture_output=True, text=True).stdout.splitlines()
if not any(path.startswith('Assets/') for path in changed):
    sys.exit(0)
editions = subprocess.run([sys.executable, coverage, '--broken'], cwd=os.path.dirname(coverage), capture_output=True, text=True, encoding='utf-8')
if editions.returncode != 0:
    print(editions.stdout[editions.stdout.find('Broken edition references:'):]
          + '\nFix them before committing (docs/features/editions.md).', file=sys.stderr)
    sys.exit(2)
