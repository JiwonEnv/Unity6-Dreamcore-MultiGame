# 등 장식 24개를 유니티 폴더로 내보냄. 사용법: bash export_back.sh <Charms 폴더>
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; cd "$(dirname "$0")"
run() { "$B" -b --factory-startup -P export_charms.py -- "$@" 2>&1 | grep -E "^OK|Error|line|File"; }
run "$1" wings:back-angel=.62,back-patchwing=.62,back-batwing=.62,back-starwing2=.62 key:back-windkey=.36 sled:back-sled=.4 back:back-sack=.34,back-present=.3 &
run "$1" back:back-house=.33@50,back-ribbon=.44,back-basket=.32,back-spools=.32,back-bigbutton=.34,back-needles=.42,back-vacuum=.36@85,back-lantern=.35 &
run "$1" back:back-catcher2=.42,back-bedroll=.36@80,back-shield=.36,back-moonbag=.34,back-comet2=.44,back-rocket=.38,back-planet=.38 flat:back-cape3=.44 &
wait
