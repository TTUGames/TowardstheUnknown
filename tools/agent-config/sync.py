"""Give ChatGPT's desktop app (Codex) the agent configuration of `.claude/`, without a second copy.

Copied into a repository as tools/agent-config/sync.py by the agents-unify skill.

    python tools/agent-config/sync.py           # link the skills, write .codex
    python tools/agent-config/sync.py --check   # exit 1 if something is missing or out of date

`.agents/skills` is a link to `.claude/skills` (a directory junction on Windows, which needs neither
admin rights nor developer mode; a symlink elsewhere): one set of SKILL.md, read by both agents.
`.codex/` holds what has no shared format, generated from its Claude source:
  .codex/agents/<name>.toml   each .claude/agents/<name>.md that has a frontmatter
  .codex/hooks.json           the hooks of .claude/settings.json
  .codex/config.toml          the MCP servers of .mcp.json
Both are local and ignored by git; rerun after editing .claude/agents, the hooks or .mcp.json.
"""

import argparse
import json
import os
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLAUDE = ROOT / ".claude"
SKILLS_LINK = ROOT / ".agents" / "skills"
CODEX = ROOT / ".codex"

# Codex runs hook commands from the repository root, and knows no CLAUDE_PROJECT_DIR.
PROJECT_DIR = re.compile(r'"?\$\{?CLAUDE_PROJECT_DIR\}?/?([^"\s]*)"?')


def split_frontmatter(text: str) -> tuple[dict, str]:
    if not text.startswith("---\n"):
        return {}, text
    end = text.index("\n---\n", 4)
    fields = {}
    for line in text[4:end].splitlines():
        key, sep, value = line.partition(":")
        if sep:
            fields[key.strip()] = value.strip().strip('"')
    return fields, text[end + 5 :]


def toml_value(value) -> str:
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (int, float)):
        return str(value)
    if isinstance(value, list):
        return "[" + ", ".join(toml_value(item) for item in value) + "]"
    return json.dumps(str(value), ensure_ascii=False)


def toml_multiline(value: str) -> str:
    escaped = value.replace("\\", "\\\\").replace('"""', '\\"""')
    return f'"""\n{escaped}"""'


def agent_toml(agent: Path) -> tuple[str, str] | None:
    fields, body = split_frontmatter(agent.read_text(encoding="utf-8").replace("\r\n", "\n"))
    if "name" not in fields:
        return None
    for sibling in (CLAUDE / "agents").glob("*.md"):
        body = body.replace(f"]({sibling.name}", f"](.claude/agents/{sibling.name}")
    return fields["name"], (
        f"name = {toml_value(fields['name'])}\n"
        f"description = {toml_value(fields.get('description', ''))}\n"
        f"developer_instructions = {toml_multiline(body.lstrip(chr(10)))}\n"
    )


def codex_hooks() -> str | None:
    settings = CLAUDE / "settings.json"
    if not settings.exists():
        return None
    hooks = json.loads(settings.read_text(encoding="utf-8")).get("hooks")
    if not hooks:
        return None
    for groups in hooks.values():
        for group in groups:
            for hook in group.get("hooks", []):
                if "command" in hook:
                    hook["command"] = PROJECT_DIR.sub(lambda m: m.group(1) or ".", hook["command"])
    return json.dumps({"hooks": hooks}, indent=2, ensure_ascii=False) + "\n"


def codex_config() -> str | None:
    mcp = ROOT / ".mcp.json"
    if not mcp.exists():
        return None
    servers = json.loads(mcp.read_text(encoding="utf-8")).get("mcpServers", {})
    lines = []
    for name, server in servers.items():
        key = name if re.fullmatch(r"[A-Za-z0-9_-]+", name) else json.dumps(name)
        lines.append(f"[mcp_servers.{key}]")
        for key in ("url", "command", "args"):
            if key in server:
                lines.append(f"{key} = {toml_value(server[key])}")
        if server.get("env"):
            lines.append(f"env = {{ {', '.join(f'{json.dumps(k)} = {toml_value(v)}' for k, v in server['env'].items())} }}")
        if server.get("headers"):
            lines.append(f"http_headers = {{ {', '.join(f'{json.dumps(k)} = {toml_value(v)}' for k, v in server['headers'].items())} }}")
        lines.append("")
    return "\n".join(lines) if lines else None


def codex_files() -> dict[Path, str]:
    files = {}
    for agent in sorted((CLAUDE / "agents").glob("*.md")) if (CLAUDE / "agents").is_dir() else []:
        converted = agent_toml(agent)
        if converted:
            files[CODEX / "agents" / f"{converted[0]}.toml"] = converted[1]
    hooks = codex_hooks()
    if hooks:
        files[CODEX / "hooks.json"] = hooks
    config = codex_config()
    if config:
        files[CODEX / "config.toml"] = config
    return files


def skills_linked() -> bool:
    return SKILLS_LINK.exists() and SKILLS_LINK.resolve() == (CLAUDE / "skills").resolve()


def link_skills() -> None:
    if skills_linked() or not (CLAUDE / "skills").is_dir():
        return
    if SKILLS_LINK.exists() or SKILLS_LINK.is_symlink():
        sys.exit(f"{SKILLS_LINK} exists and is not a link to .claude/skills: move it away, then rerun")
    SKILLS_LINK.parent.mkdir(parents=True, exist_ok=True)
    if os.name == "nt":
        subprocess.run(["cmd", "/c", "mklink", "/J", str(SKILLS_LINK), str(CLAUDE / "skills")], check=True, capture_output=True)
    else:
        SKILLS_LINK.symlink_to(Path("..") / ".claude" / "skills", target_is_directory=True)


def drift() -> list[str]:
    found = []
    if (CLAUDE / "skills").is_dir() and not skills_linked():
        found.append(".agents/skills (not linked to .claude/skills)")
    expected = codex_files()
    for path, text in expected.items():
        if not path.exists() or path.read_text(encoding="utf-8").replace("\r\n", "\n") != text:
            found.append(path.relative_to(ROOT).as_posix())
    if (CODEX / "agents").is_dir():
        for stale in (CODEX / "agents").glob("*.toml"):
            if stale not in expected:
                found.append(f"{stale.relative_to(ROOT).as_posix()} (no source left)")
    return found


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true", help="only report what is missing, write nothing")
    args = parser.parse_args()

    if args.check:
        missing = drift()
        for path in missing:
            print(f"out of date: {path}")
        if missing:
            print("Run: python tools/agent-config/sync.py")
        return 1 if missing else 0

    link_skills()
    files = codex_files()
    if (CODEX / "agents").is_dir():
        for stale in (CODEX / "agents").glob("*.toml"):
            if stale not in files:
                stale.unlink()
    for path, text in files.items():
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8", newline="\n")
    print(f".agents/skills -> .claude/skills, {len(files)} file(s) written in .codex")
    return 0


if __name__ == "__main__":
    sys.exit(main())
