#!/bin/bash
# APK'yı emülatöre kurar, açar, ekran görüntüsü ve günlük alır.
mkdir -p emu
P=com.feritbycn.streetkings
adb install -r StreetKings.apk || exit 1
adb logcat -c
adb shell am start -W -n $P/.MainActivity
for i in 1 2 3; do sleep 20; adb exec-out screencap -p > emu/$i.png; done
adb shell wm size > emu/boyut.txt
adb logcat -d -s StreetKings:V AndroidRuntime:E chromium:V > emu/gunluk.txt
cat emu/gunluk.txt | tail -40
adb shell pidof $P > emu/pid.txt || { echo "Uygulama kapanmış"; exit 1; }
if grep -q "FATAL EXCEPTION\|WebView kapandı\|ERROR " emu/gunluk.txt; then echo "Günlükte hata var"; exit 1; fi
