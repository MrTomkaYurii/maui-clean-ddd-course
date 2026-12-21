#!/usr/bin/env bash
# Дослід: що саме захищає підпис. Ключ тут навчальний, пароль навмисно простий; для застосунку так не роблять.
set -u
work=$(mktemp -d); cd "$work"
keytool -genkeypair -keystore demo.keystore -alias demo -keyalg RSA -keysize 2048 -validity 30 \
        -storepass demo-pass -dname "CN=Demo studio" 2>/dev/null

echo "версія 1.0" > app.txt
jar cf app.jar app.txt
jarsigner -keystore demo.keystore -storepass demo-pass app.jar demo > /dev/null 2>&1
echo "1. Підписаний пакет:";     jarsigner -verify app.jar 2>/dev/null | grep -m1 -E "verified|unsigned"

echo "версія 1.0 зі зміною" > app.txt
jar uf app.jar app.txt
echo "2. Той самий пакет після зміни вмісту:"; jarsigner -verify app.jar 2>/dev/null | grep -m1 -E "verified|unsigned|digest" || jarsigner -verify app.jar 2>&1 | grep -m1 -iE "digest|security"
