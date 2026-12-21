# 사용법: run.sh P1.0|P2.0   같은 그림과 같은 면 수 제한으로 몸·옷·귀·단추를 하나씩 만든다
cd "$(dirname "$0")"; M=$1; P=$(echo $M | cut -d. -f1 | tr P p); mkdir -p out logs
date "+start %F %T" > logs/$P.time
one() { n=$1; f=$2; shift 2
  s=$(date +%s.%N); tripo make "$@" --model $M -p texture=true -p pbr=true -p face_limit=$f --out out/$P-$n --name fox-$n-$P --json --yes --no-open > logs/$P-$n.json 2> logs/$P-$n.err
  echo "$n rc=$? $(python -c "import time;print(round(time.time()-$s,1))")s" >> logs/$P.time; }
i=inputs
one body 3000 $i/body_noeyes_front.png $i/body_noeyes_left.png $i/body_noeyes_back.png $i/body_noeyes_right.png &
one outfit 6000 $i/08_outfit_front.png $i/08_outfit_left.png $i/08_outfit_back.png $i/08_outfit_right.png &
one ears 1500 $i/ears_fox_front.png &
one button 800 $i/button_front.png &
wait; date "+end %F %T" >> logs/$P.time
