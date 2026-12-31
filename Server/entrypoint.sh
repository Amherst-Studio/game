#!/bin/sh
set -eu
umask 077

fail() { echo "amherst-server: $1" >&2; exit 64; }

case "$AMHERST_PORT" in ''|*[!0-9]*) fail "AMHERST_PORT must be a number" ;; esac
[ "$AMHERST_PORT" -ge 1024 ] && [ "$AMHERST_PORT" -le 65535 ] || fail "AMHERST_PORT must be 1024 to 65535"
case "$AMHERST_PLAYERS" in [1-4]) ;; *) fail "AMHERST_PLAYERS must be 1 to 4" ;; esac

[ -z "${AMHERST_CODE:-}" ] || fail "Remove AMHERST_CODE. The server uses /data/session-code."
chmod 700 /data || fail "/data must belong to UID 10001"
[ -w /data ] || fail "/data must be writable"
export AMHERST_CODE_FILE=/data/session-code
[ ! -L "$AMHERST_CODE_FILE" ] || fail "The session code must be a regular file"
if [ ! -e "$AMHERST_CODE_FILE" ]; then
  # Publish only a complete code. Never replace an existing secret.
  tmp=$(mktemp /data/.session-code.XXXXXXXX)
  LC_ALL=C tr -dc 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789' < /dev/urandom | head -c 6 > "$tmp"
  [ "$(wc -c < "$tmp")" -eq 6 ] || fail "Could not generate a session code"
  printf '\n' >> "$tmp"
  ln "$tmp" "$AMHERST_CODE_FILE"
  rm -f "$tmp"
fi
[ -f "$AMHERST_CODE_FILE" ] || fail "The session code must be a regular file"
chmod 600 "$AMHERST_CODE_FILE"

rm -f /tmp/amherst.alive /tmp/amherst.stop
# Ask the game loop to save. A trapped signal can interrupt wait before the player exits.
stopping=0
stop() {
  trap '' TERM INT
  stopping=1
  touch /tmp/amherst.stop || kill -TERM "$child"
}
trap stop TERM INT
/opt/amherst/AmherstServer.x86_64 -batchmode -nographics -logFile - -coop16Server "$@" &
child=$!
status=0
wait "$child" || status=$?
if [ "$stopping" -eq 1 ] && [ "$status" -gt 128 ]; then
  wait "$child"
else
  exit "$status"
fi
