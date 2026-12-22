#!/bin/bash
set -euo pipefail
TASK_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
if [[ ! -f "$TASK_ROOT/builds/WebGL/index.html" ]]; then
  bash "$TASK_ROOT/tools/build_web.sh"
fi
exec python3 -u -m http.server 8099 --bind 127.0.0.1 --directory "$TASK_ROOT/builds/WebGL"
