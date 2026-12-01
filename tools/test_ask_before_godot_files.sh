#!/bin/sh
# Tests tools/ask-before-godot-files.sh: each case pipes a hook input to it and checks whether it asks.
#
# Usage: sh tools/test_ask_before_godot_files.sh

cd "$(git rev-parse --show-toplevel)" || exit 1
failures=0

expect() {
    output=$(printf '%s' "$2" | sh tools/ask-before-godot-files.sh)
    if [ -n "$output" ]; then got=ask; else got=pass; fi
    if [ "$got" != "$1" ]; then
        echo "FAIL: wanted $1, got $got: $2"
        failures=$((failures + 1))
    fi
}

expect ask '{"tool_name":"Edit","tool_input":{"file_path":"C:\\Code\\game\\hud_view.tscn"}}'
expect ask '{"tool_name":"Write","tool_input":{"file_path":"C:/Code/game/GameClockView.cs.uid"}}'
expect ask '{"tool_name":"Edit","tool_input":{"file_path":"C:/Code/game/themes/HudTextTheme.tres"}}'
expect pass '{"tool_name":"Edit","tool_input":{"file_path":"C:/Code/game/HudView.cs"}}'

expect pass '{"tool_name":"Bash","tool_input":{"command":"git diff --stat HEAD -- game/Hud/hud_view.tscn; echo done"}}'
expect pass '{"tool_name":"Bash","tool_input":{"command":"grep -n \"uid\" game/Hud/hud_view.tscn | head -5"}}'
expect pass '{"tool_name":"Bash","tool_input":{"command":"sed -n 1,10p game/a.tscn > out.txt 2>&1"}}'
expect pass '{"tool_name":"Bash","tool_input":{"command":"cd /c/Code && git log --oneline -- game/a.tres"}}'
expect pass '{"tool_name":"Bash","tool_input":{"command":"find game -name \"*.uid\" | wc -l"}}'
expect pass '{"tool_name":"PowerShell","tool_input":{"command":"Get-Content game/a.tscn | Select-String uid"}}'
expect pass '{"tool_name":"Bash","tool_input":{"command":"dotnet test tests/TheLastGate.Tests"}}'
expect pass '{"tool_name":"Bash","tool_input":{"command":"cat foo.uidx"}}'

expect ask '{"tool_name":"Bash","tool_input":{"command":"sed -i s/a/b/ game/Hud/hud_view.tscn"}}'
expect ask '{"tool_name":"Bash","tool_input":{"command":"cat a.tscn > b.tscn"}}'
expect ask '{"tool_name":"Bash","tool_input":{"command":"echo x >> game/a.tres"}}'
expect ask '{"tool_name":"Bash","tool_input":{"command":"git diff a.tscn && git checkout -- game/a.tscn"}}'
expect ask '{"tool_name":"Bash","tool_input":{"command":"cp x game/a.uid"}}'
expect ask '{"tool_name":"Bash","tool_input":{"command":"python - <<EOF\nopen(\"a.tscn\",\"w\")\nEOF"}}'
expect ask '{"tool_name":"Bash","tool_input":{"command":"find game -name \"*.uid\" -delete"}}'
expect ask '{"tool_name":"PowerShell","tool_input":{"command":"Set-Content game/a.tres x"}}'

expect pass '{"tool_name":"mcp__godot-mcp-toolkit__editor_save_scene","tool_input":{"path":"res://a.tscn"}}'

if [ "$failures" -gt 0 ]; then
    echo "$failures failed"
    exit 1
fi
echo "All cases passed"
