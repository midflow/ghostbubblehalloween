#!/bin/bash
# Run locally in Terminal. Never pipe credentials or enable shell tracing.
set +x
set -euo pipefail
umask 077
dir="$HOME/Documents/SigningKeys/GhostBubble"
name=ghostbubble-upload.jks
jdk="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/OpenJDK"
for candidate in "$jdk" "/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/OpenJDK" "${JAVA_HOME:-}" "$(/usr/libexec/java_home 2>/dev/null || true)"; do
    if [[ -n "$candidate" && -x "$candidate/bin/keytool" ]]; then
        keytool="$candidate/bin/keytool"
        break
    fi
done
: "${keytool:?Install Unity Android OpenJDK first}"
mkdir -p "$dir"
cd "$dir"
mkdir .creating || { echo "Another signing session or incomplete run. Inspect the directory first."; exit 1; }
trap 'rmdir .creating' EXIT
for f in "$name" public_certificate.pem fingerprints.txt; do
    if [[ -e "$f" || -L "$f" ]]; then echo "Refusing to overwrite $f"; exit 1; fi
done
[[ -t 0 ]] || { echo "Run interactively in Terminal."; exit 1; }
echo "Keep a unique password in your password manager. Press Return at the key password prompt to reuse the store password."
"$keytool" -genkeypair -keystore "$name" -storetype JKS -alias ghostbubble \
    -keyalg RSA -keysize 2048 -sigalg SHA256withRSA -validity 10000 \
    -dname "CN=Ghost Bubble Upload, O=Midflow"
"$keytool" -exportcert -keystore "$name" -alias ghostbubble -rfc -file public_certificate.pem
for hash in sha1 sha256; do
    openssl x509 -in public_certificate.pem -noout -fingerprint "-$hash"
done | tee fingerprints.txt
echo "Back up the keystore in two encrypted locations. Store passwords separately. Never share the JKS."
