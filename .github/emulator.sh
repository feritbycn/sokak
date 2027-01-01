#!/bin/bash
# APK'yı emülatöre kurar, menüden maça girer, oyunun oynandığını günlükten doğrular.
mkdir -p emu
P=com.feritbycn.streetkings
gunluk() { adb logcat -d -s StreetKings:V AndroidRuntime:E chromium:V; }
durum() { gunluk | grep -o 'SKDURUM {.*}' | tail -1 | cut -c9-; }
al() { durum | jq -r "$1" 2>/dev/null; }
bekle() { for i in $(seq 1 40); do [ "$(al "$1")" = "$2" ] && return 0; sleep 3; done; bitir "Beklenen durum gelmedi: $1 = $2"; }
dokun() { adb shell input tap $(al ".$1" | tr ',' ' '); }
bitir() {
  adb exec-out screencap -p > emu/son.png; gunluk > emu/gunluk.txt; tail -40 emu/gunluk.txt
  echo "::error title=Emülatör::$1 | son durum: $(durum) | $(grep -iE 'FATAL|Exception|ERROR|WebView kapandı' emu/gunluk.txt | head -3 | cut -c1-300 | tr '\n' ' ')"; exit 1
}
adb install -r StreetKings.apk || exit 1
# Android'in bir kez gösterdiği "tam ekran" bilgi penceresi (kullanıcı "Anladım" der) testte kapatılır.
adb shell settings put secure immersive_mode_confirmations confirmed
adb logcat -c
adb shell am start -W -n $P/.MainActivity
bekle .mod menu; sleep 5; adb exec-out screencap -p > emu/1-menu.png
dokun mM; sleep 4; adb exec-out screencap -p > emu/1-market.png; adb shell input keyevent 4; sleep 4; [ "$(al .mod)" = menu ] || bitir 'Market kapanmadı'
dokun go; sleep 6; dokun go
bekle .mod play; bekle .mac play; A=$(al '.top|tostring')
adb exec-out screencap -p > emu/2-mac.png
for i in 1 2 3 4 5 6; do dokun bP; sleep 3; dokun bS; sleep 3; done
adb exec-out screencap -p > emu/3-mac.png; B=$(al '.top|tostring'); S=$(durum)
[ "$A" != "$B" ] || bitir "Top hiç hareket etmedi"
[ "$(al .dok)" -ge 6 ] || bitir "Dokunuşlar oyuna ulaşmadı: $(al .dok)"
[ "$(al .hata)" = null ] || bitir "Oyun hatası"
odak() { adb shell dumpsys window | grep -E 'mCurrentFocus|mFocusedApp' | tr -s ' ' | sort -u | tr '\n' ' '; adb shell dumpsys input | grep -A3 -E 'FocusedWindows|FocusRequests' | tr -s ' ' | tr '\n' ' ' | cut -c1-500; }
echo "::notice title=Odak::$(odak) | pencereler: $(adb shell dumpsys window windows | grep -oE 'Window #[0-9]+ Window\{[^}]*' | sed 's/Window{[0-9a-f]* //' | tr '\n' ';' | cut -c1-700)"
geri() { adb shell input keyevent 4; sleep 5; echo "$1: mod=$(al .mod) ulaşan=$(gunluk | grep -c 'Geri tu')"; }
T1=$(geri ilk); T2=""; T3=""
[ "$(al .mod)" = pause ] || T2=$(geri ikinci)
[ "$(al .mod)" = pause ] || { adb shell input tap 1200 540; sleep 2; T3=$(geri dokunmadan-sonra); }
echo "::notice title=Geri tuşu::$T1 / $T2 / $T3 / $(adb logcat -d | grep -iE 'Dropping event|no focused window|ANR in|isn.t responding' | tail -4 | cut -c1-250 | tr '\n' ' ')"
bekle .mod pause
adb shell input keyevent 3; sleep 4; adb shell am start -W -n $P/.MainActivity; sleep 8
adb shell pidof $P || bitir "Uygulama kapanmış"
gunluk > emu/gunluk.txt
grep -qE "FATAL EXCEPTION|WebView kapandı" emu/gunluk.txt && bitir "Çökme var"
echo "::notice title=Emülatör testi geçti::$S"
