#!/usr/bin/env bash
# fails if a file other than Ui/Theme.cs names a colour. Slappy/ is skipped, its vectors are positions
set -euo pipefail
cd "$(dirname "$0")/../SlappyHook"
hits=$(grep -rnE 'new Vector4\(|new Vector3\([0-9.]+f|ImGuiColors|ImGuiCol\.|\.Colors\[|0x[0-9A-Fa-f]{8}u?\b|PushStyleColor|ImRaii\.PushColor' \
  --include='*.cs' . | grep -v -e '^./obj/' -e '^./bin/' -e '^./Ui/Theme.cs:' -e '^./Slappy/' || true)
if [[ -n "$hits" ]]; then
  echo "Colours outside Ui/Theme.cs:"
  echo "$hits"
  exit 1
fi
echo "Colour check: no colours outside Ui/Theme.cs."
