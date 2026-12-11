#!/bin/bash
# Usage: Tools/Art/holiday/generate.sh <name> [nocommon]
# Builds the prompt from prompts/common.txt + prompts/<name>.txt (banner/frost/snow/garland-like assets skip common),
# attaches style_ref.png and asks Codex to generate one image with its image tool and save it to src/<name>.png.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
NAME="$1"
OUT="$HERE/src/$NAME.png"
PROMPT="$HERE/prompts/$NAME.txt"
TMP="$HERE/src/.$NAME.prompt.txt"
{
  if [ "$2" != "nocommon" ]; then cat "$HERE/prompts/common.txt"; fi
  cat "$PROMPT"
  echo
  echo "Use your built-in image generation tool to create this image (do not draw it with code, PIL or SVG). After generating, copy the resulting image file to this exact path: $OUT . Then reply with the single word DONE."
} > "$TMP"
codex exec --skip-git-repo-check --sandbox workspace-write --add-dir "$HERE/src" -C "$HERE/src" -i "$HERE/prompts/style_ref.png" - < "$TMP" > "$HERE/src/.$NAME.log" 2>&1 || true
rm -f "$TMP"
ls -la "$OUT" 2>/dev/null || echo "MISSING $NAME"
