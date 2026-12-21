# 사용법: run.sh <이름 꼬리> <동물...>   귀 한 쌍을 네 면 그림과 P1으로 만든다 (여우 테스트의 옷과 같은 모델, 한 번에 50크레딧)
cd "$(dirname "$0")"; T=$1; shift; date "+start %F %T" >> logs/time.txt
one() { n=$1; i=inputs/ears_$n; s=$(date +%s)
  tripo make ${i}_front.png ${i}_left.png ${i}_back.png ${i}_right.png --model P1.0 -p texture=true -p pbr=true -p face_limit=1500 --out out/$n$T --name ears-$n$T --json --yes --no-open > logs/$n$T.json 2> logs/$n$T.err
  echo "$n$T rc=$? $(($(date +%s)-s))s" >> logs/time.txt; }
for n in "$@"; do one $n & done; wait; date "+end %F %T" >> logs/time.txt
