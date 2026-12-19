#!/bin/bash
set -euo pipefail
umask 077
cd "$(git rev-parse --show-toplevel)"
dir="$HOME/Library/Application Support/GhostBubble"
mkdir -p "$dir"
bin="$dir/GhostBubbleSigner"
[[ ! -e "$bin" && ! -L "$bin" ]] || { echo "Signer already installed. Refusing replacement."; exit 1; }
work=$(mktemp -d "$dir/install.XXXXXX")
/usr/bin/swiftc -O Tools/Signing/GhostBubbleSigner.swift -o "$work/GhostBubbleSigner"
/usr/bin/codesign --verify "$work/GhostBubbleSigner"
chmod 700 "$work/GhostBubbleSigner"
ln "$work/GhostBubbleSigner" "$bin"
unlink "$work/GhostBubbleSigner"
rmdir "$work"
