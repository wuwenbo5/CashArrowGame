#!/bin/bash
set -eu
ROOT="/Users/wuwenbo/work/decompilerSkill/ArrowCash_WithdrawGame/ArrowCashReplica"
IM="/Users/wuwenbo/.codex/skills/apk-to-cocos-android/scripts/imagemagick.sh"
bash "$IM" --check
bash "$IM" -size 512x512 gradient:\#ae94ff-\#6846c0 -fill white -stroke white -strokewidth 46 -fill none -draw 'path "M 140,370 L 140,250 Q 140,220 170,220 L 330,220 L 330,125"' -stroke none -fill white -draw 'polygon 270,150 330,75 390,150' "$ROOT/Assets/Resources/Recovery/Launcher.png"
