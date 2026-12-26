#!/bin/sh
# Checks the settings and starts the server. The session code travels in the environment, not in
# the command line, where every process on the machine could read it.
set -eu

fail() { echo "amherst-server: $1" >&2; exit 64; }

case "$AMHERST_PORT" in ''|*[!0-9]*) fail "AMHERST_PORT must be a number" ;; esac
[ "$AMHERST_PORT" -ge 1024 ] && [ "$AMHERST_PORT" -le 65535 ] || fail "AMHERST_PORT must be 1024 to 65535"
case "$AMHERST_PLAYERS" in [1-4]) ;; *) fail "AMHERST_PLAYERS must be 1 to 4" ;; esac

if [ -z "${AMHERST_CODE:-}" ]; then
  # One code for the life of the volume. Letters and digits that are easy to tell apart.
  if [ ! -s /data/session-code ]; then
    code=$(LC_ALL=C tr -dc 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789' < /dev/urandom | head -c 6)
    (umask 077; printf '%s\n' "$code" > /data/session-code)
  fi
  AMHERST_CODE=$(cat /data/session-code)
fi
case "$AMHERST_CODE" in ??????) ;; *) fail "AMHERST_CODE must have 6 characters" ;; esac
case "$AMHERST_CODE" in *[!A-Z0-9]*) fail "AMHERST_CODE may hold only A to Z and 0 to 9" ;; esac
export AMHERST_CODE

rm -f /tmp/amherst.alive
echo "Amherst server on UDP port $AMHERST_PORT, up to $AMHERST_PLAYERS players, session code $AMHERST_CODE"
exec /opt/amherst/AmherstServer.x86_64 -batchmode -nographics -logFile - -coop16Server "$@"
