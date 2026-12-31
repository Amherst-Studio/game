# Amherst server

Runs the shared world for up to four players on a Linux machine, with no graphics card and nobody playing on it.

## Build

Use a clean game checkout with the town data and Unity 6000.7.0f1 with *Linux Dedicated Server Build Support*. Leave out private clothes and store packs. Unset `AMHERST_TESTS` and move any previous `../_builds/server/` package aside.

```sh
unity run . --editor-version 6000.7.0f1 -- -executeMethod BuildServer.Linux
```

Copy only `../_builds/server/` to an x86-64 Linux machine with Dockerfile 1.14 or newer. Include `.dockerignore`. Keep `server-local-*` and the `server-tests` probe build private.

## Run

```sh
cd server
docker compose up -d --build
docker compose exec amherst cat /data/session-code
```

Read the code in a private terminal. Players choose **Play together**, then **Join by address**, and enter the address, port and code.

## Settings

Put them in a file called `.env` next to `docker-compose.yml`.

| Name | Default | Meaning |
| --- | --- | --- |
| `AMHERST_HOST_IP` | 127.0.0.1 | Host address to publish on. Use the VPN address for friends. |
| `AMHERST_PORT` | 47616 | UDP port on the host machine |
| `AMHERST_PLAYERS` | 4 | 1 to 4 |
| `AMHERST_NAME` | Amherst | Name in the list of games |

## Running a server

- **Access.** Compose publishes one UDP port on this computer only by default. A public address exposes the game to anyone who can reach that port. Traffic is unencrypted. Prefer a private VPN and allow only friends through the firewall.
- **Code.** Remove any old `AMHERST_CODE` setting. The server keeps its six-character code in the `world` volume. Anyone with it can join. Never reuse a password. To rotate a code, run `docker compose stop`, then `docker compose run --rm --no-deps --entrypoint rm amherst /data/session-code` and `docker compose up -d`. Rotate after upgrading from a version that logged codes.
- **Backups.** Stop the server and back up the entire `world` volume privately. Keep its files owned by UID 10001. Restore to the same Compose project while stopped. `docker compose down -v` deletes the world.
- **Updates.** Rebuild clients and server from the same scripts. Review the base image digest for security updates and rebuild with `docker compose build --no-cache`, then `docker compose up -d`.
- **Limits.** Up to four players share four CPUs and 6 GB of memory. Check `docker compose ps` and logs. Exited servers restart unless stopped. If a running server stays unhealthy, inspect its logs and restart it manually.
