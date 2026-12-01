#!/bin/sh
# A Claude Code PreToolUse hook. Godot scenes (.tscn), resources (.tres) and uid files (.uid) are
# changed in the Godot editor, through its MCP tools, so any other change to one asks the user first:
# an Edit or Write of one, or a shell command that names one and isn't wholly read-only.
#
# Usage: tools/ask-before-godot-files.sh   reads the hook's JSON input on stdin

godot_file='\.(tscn|tres|uid)([^A-Za-z0-9_]|$)'

input=$(cat)
tool=$(printf '%s' "$input" | sed -n 's/.*"tool_name"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' | head -n 1)

ask() {
    printf '{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"ask","permissionDecisionReason":"%s"}}\n' "$1"
    exit 0
}

# True when every command in the line only reads: a known reader, with no in-place flag and no
# redirect into a Godot file. Quoting isn't parsed, so a separator inside quotes splits a command;
# that can only make a command look less read-only, never more.
read_only() {
    printf '%s\n' "$1" | GODOT_FILE="$godot_file" awk '
        BEGIN { godot = ENVIRON["GODOT_FILE"]
                readers = "^(cat|head|tail|grep|rg|wc|ls|sort|uniq|cut|diff|file|stat|less|echo|printf|cd|test|true|awk|sed|find|Get-Content|gc|Select-String|sls|Get-ChildItem|dir|Test-Path|Get-Item)$"
                git_readers = "^(diff|show|log|status|blame|ls-files|ls-tree|grep|cat-file|rev-parse|branch)$"
                all = 1 }
        { line = line $0 "\n" }
        END {
            count = split(line, parts, /\|\||&&|[;|\n]/)
            for (part = 1; part <= count; part++) {
                command = parts[part]
                gsub(/^[ \t]+|[ \t]+$/, "", command)
                if (command == "") continue
                while (command ~ /^[A-Za-z_][A-Za-z0-9_]*=[^ ]* /) sub(/^[^ ]+ +/, "", command)
                split(command, words, /[ \t]+/)
                name = words[1]; sub(/^.*[\/\\]/, "", name)
                if (name !~ readers && !(name == "git" && words[2] ~ git_readers)) { all = 0; break }
                if ((name == "sed" && command ~ /(^| )-[a-zA-Z]*i/) || (name == "find" && command ~ /-(delete|exec|execdir|ok)( |$)/)) { all = 0; break }
                redirect = command
                gsub(/[0-9]*>&[0-9]+/, "", redirect)
                if (match(redirect, />+[ \t]*[^ \t]+/) && substr(redirect, RSTART, RLENGTH) ~ godot) { all = 0; break }
            }
            exit all ? 0 : 1
        }'
}

case "$tool" in
    Edit | Write | NotebookEdit)
        path=$(printf '%s' "$input" | sed -n 's/.*"file_path"[[:space:]]*:[[:space:]]*"\(\([^"\\]\|\\.\)*\)".*/\1/p' | head -n 1)
        case "$path" in
            *.tscn | *.tres | *.uid)
                ask "Godot scenes, resources and uid files are changed in the editor through its MCP tools. Allow this change outside the editor?"
                ;;
        esac
        ;;
    Bash | PowerShell)
        command=$(printf '%s' "$input" | sed -n 's/.*"command"[[:space:]]*:[[:space:]]*"\(\([^"\\]\|\\.\)*\)".*/\1/p' | head -n 1 |
            sed 's/\\n/\n/g; s/\\t/\t/g; s/\\"/"/g; s/\\\\/\\/g')
        if printf '%s' "$command" | grep -Eq "$godot_file" && ! read_only "$command"; then
            ask "This command names a Godot scene, resource or uid file and may change it; those are changed in the editor through its MCP tools. Allow it?"
        fi
        ;;
esac
