# 사용법: run.sh 목록.yaml 로그이름 동시개수
date "+start %F %T" > logs/$2.time
tripo batch run $1 --concurrency $3 --retries 0 --yes --no-open 2>&1 | python -u -c "
import sys,time
t=time.time()
for l in sys.stdin: print(f'[{time.time()-t:6.1f}s] {l.rstrip()}',flush=True)" > logs/$2.log
date "+end %F %T" >> logs/$2.time
