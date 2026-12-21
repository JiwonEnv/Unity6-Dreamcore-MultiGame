# 장식 33개를 유니티 폴더로 내보냄. 사용법: bash export_all.sh <Charms 폴더>
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; cd "$(dirname "$0")"
run() { "$B" -b --factory-startup -P export_charms.py -- "$@" 2>&1 | grep -E "^OK|Error|line|File"; }
run "$1" hang:orn-ball-2=.09,orn-star=.085,orn-snowman=.09,orn-gingerbread=.08,orn-bell=.07,orn-gift=.07,orn-pinecone=.075,orn-tree=.095,orn-stocking=.095 hangv:orn-candycane=.095 &
run "$1" clasp:part-pin=.046 ring:part-ring=.024 cord:part-loop=.036 hangv:charm-key=.1 hang:charm-spool=.075,charm-bottle=.08,charm-pincushion=.07,charm-lock=.08,xmas-bells=.085 pin:charm-moon=.095 &
run "$1" pin:xmas-wreath=.105,xmas-holly=.09,xmas-reindeer=.1,xmas-mitten=.1,xmas-snowflake2=.1,xmas-bow=.095,xmas-mistletoe=.09,xmas-candy=.085,xmas-hat=.1,charm-cloud=.115,charm-heart=.085,charm-button=.075,charm-sheep=.095 &
wait
