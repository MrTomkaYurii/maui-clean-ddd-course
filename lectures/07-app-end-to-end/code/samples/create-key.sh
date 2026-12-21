# Один раз, на комп'ютері власника. keytool запитає паролі та дані власника.
keytool -genkeypair -v -keystore gymbooking.keystore -alias gymbooking \
        -keyalg RSA -keysize 2048 -validity 10000

# Вміст файлу для секрету ANDROID_KEYSTORE_BASE64, одним рядком.
base64 -w 0 gymbooking.keystore
