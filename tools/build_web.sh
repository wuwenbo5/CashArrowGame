#!/bin/bash
set -euo pipefail
TASK_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
exec /Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "$TASK_ROOT" -buildTarget WebGL -quit \
  -executeMethod RecoveryBuild.BuildWebGL -logFile "$TASK_ROOT/validation/build-webgl.log"
