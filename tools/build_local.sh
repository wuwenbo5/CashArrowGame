#!/bin/bash
set -eu
ROOT="/Users/wuwenbo/work/decompilerSkill/ArrowCash_WithdrawGame/ArrowCashReplica"
exec /Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$ROOT" -buildTarget StandaloneOSX -quit -executeMethod RecoveryBuild.BuildMac -logFile "$ROOT/validation/build-graphics.log"
