#!/system/bin/sh
# Stream with adb -d shell -T sh -s, only on a dedicated, authorized Samsung.
# Enter a fresh first boss with QA preview before starting.
set -eu
app=com.midflow.ghostbubble.qa
[ "$(getprop ro.product.model)" = SM-G998B ]
wm size | grep -q '1080x2400'
pid=$(pidof "$app")
case "$pid" in ''|*[!0-9]*) exit 43;; esac
guard(){
 [ "$(pidof "$app")" = "$pid" ] && dumpsys window |grep mCurrentFocus|grep -Fq "$app/com.unity3d.player.UnityPlayerActivity" || exit 44
}
last(){ logcat -d -b main -v monotonic --pid="$pid" -s Unity 2>/dev/null |grep "G09_$1" | tail -1; }
tap(){ guard; input tap "$1" "$2"; sleep .70; }
now(){ awk '{print int($1*100)}' /proc/uptime; }
guard
last OPEN |grep -q 'G09_OPEN 6 .*practice=True'
layer=$(dumpsys SurfaceFlinger --list|grep -oE 'SurfaceView\[com.midflow.ghostbubble.qa/[^ ]+\(BLAST\)#[0-9]+'|head -1)
[ -n "$layer" ]
start=$(now)
sample(){
 guard
 printf 'FRAME %s ' "$(( $(now) - start ))"
 dumpsys SurfaceFlinger --latency "$layer" | awk 'NF==3 && $2>0 && $2<4e18 {printf "%s ", $2} END {print ""}'
}
memory(){
 guard
 pss=$(dumpsys meminfo "$pid"|awk '/TOTAL PSS:/{print $3; exit}')
 [ "$pss" -gt 0 ]
 echo "PSS $i $stage $1 $(( $(now) - start )) $pss"
}
sample
i=1
stage=6
while [ "$i" -le 50 ];do
 if [ "$i" = 18 ] || [ "$i" = 35 ];then
  tap 953 542
  sample
  tap 540 1359
  sleep .55
  sample
  tap 948 711
  sample
  tap 845 1319
  sleep .8
  stage=$((stage+6))
  last OPEN |grep -q "G09_OPEN $stage .*practice=True"
 fi
 prior=$(last RETRY)
 turn=1
 for x in 592 833 540 245;do
  guard
  input swipe "$x" 1093 "$x" 1093 330
  sleep .6
  sample
  sleep .65
  last SHOT |grep -q "G09_SHOT $stage turn=$turn " || exit 46
  turn=$((turn+1))
  sample
 done
 tap 953 542
 sample
 tap 540 1179
 sample
 receipt=$(last RETRY)
 [ "$receipt" != "$prior" ]
 echo "$receipt" | grep -q "G09_RETRY $stage turn=0"
 echo "RETRY $i $receipt"
 memory 0
 while [ "$(( $(now) - start ))" -lt "$(( i*2405-520 ))" ];do sleep .7; sample; done
 memory 1
 while [ "$(( $(now) - start ))" -lt "$(( i*2405 ))" ];do sleep .7; sample; done
 i=$((i+1))
done
sample
guard
echo "DONE $(( $(now) - start ))"
