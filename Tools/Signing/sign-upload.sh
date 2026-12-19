#!/bin/bash
set +x
set -euo pipefail
umask 077
export LC_ALL=C
cd "$(git rev-parse --show-toplevel)"
jdk="${JAVA_HOME:-$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/OpenJDK}"
dir="$HOME/Documents/SigningKeys/GhostBubble"
input="${1:?Pass the upload Gradle project path}"
[[ "$(basename "$input")" == upload && -f "$input/launcher/build.gradle" ]]
unsigned="$input/launcher/build/outputs/bundle/release/launcher-release.aab"
output="$input/GhostBubble-Upload-Signed.aab"
[[ -s "$unsigned" && ! -e "$output" && ! -L "$output" ]]
mode="${2:-manual}"
[[ "$mode" == --keychain || ( "$mode" == manual && -t 0 ) ]]
[[ -s "$dir/public_certificate.pem" && -s "$dir/ghostbubble-upload.jks" ]]
bash Tools/Signing/verify-upload.sh "$unsigned"
python3 - "$unsigned" <<'PY'
import re,sys,zipfile
with zipfile.ZipFile(sys.argv[1]) as z:
    if any(re.fullmatch(r'META-INF/[^/]+\.(SF|RSA|EC|DSA)',n,re.I) for n in z.namelist()):
        sys.exit('Already signed')
    if b'com.midflow.ghostbubble' not in z.read('base/manifest/AndroidManifest.xml'):
        sys.exit('Wrong bundle')
PY
tmp=$(mktemp -d "$input/sign.XXXXXX")
if [[ "$mode" == --keychain ]]; then
    "$HOME/Library/Application Support/GhostBubble/GhostBubbleSigner" sign "$unsigned" "$tmp/signed.aab"
else
"$jdk/bin/jarsigner" -keystore "$dir/ghostbubble-upload.jks" -storetype JKS \
    -sigalg SHA256withRSA -digestalg SHA-256 -signedjar "$tmp/signed.aab" "$unsigned" ghostbubble
fi
"$jdk/bin/jarsigner" -J-Duser.language=en -verify "$tmp/signed.aab" > "$tmp/verification.txt"
grep -F 'jar verified.' "$tmp/verification.txt"
"$jdk/bin/keytool" -printcert -jarfile "$tmp/signed.aab" -rfc > "$tmp/signer.pem"
openssl x509 -in "$dir/public_certificate.pem" -outform DER -out "$tmp/expected.der"
openssl x509 -in "$tmp/signer.pem" -outform DER -out "$tmp/actual.der"
cmp "$tmp/expected.der" "$tmp/actual.der"
bash Tools/Signing/verify-upload.sh "$tmp/signed.aab"
ln "$tmp/signed.aab" "$output"
shasum -a 256 "$output"
