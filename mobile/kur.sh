#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
flutter create --org com.porsiyon --project-name porsiyon --platforms=android,ios .
rm -f test/widget_test.dart
python3 - <<'PY'
import re
path = "android/app/src/main/AndroidManifest.xml"
xml = open(path, encoding="utf-8").read()
if "android.permission.INTERNET" not in xml:
    xml = re.sub(r"(<manifest[^>]*>)", r'\1\n    <uses-permission android:name="android.permission.INTERNET"/>', xml, count=1)
xml = re.sub(r'android:label="[^"]*"', 'android:label="Porsiyon"', xml)
open(path, "w", encoding="utf-8").write(xml)
PY
flutter pub get
echo "Hazır. Çalıştırmak için: flutter run"
