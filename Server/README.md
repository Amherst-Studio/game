# Amherst server

Runs the shared world for up to four players on a Linux machine, with no graphics card and nobody playing on it.

## Build

The server is a normal Unity build, so this step needs the game project, the Sprint 15 assets and Unity 6000.7.0f1 with *Linux Dedicated Server Build Support*. It works on Windows and Mac.

```sh
unity run . --editor-version 6000.7.0f1 -- -executeMethod BuildServer.Linux
```

The result is `../_builds/server/`. It holds everything Docker needs, so you can copy just that folder to the server machine.

## Run

```sh
cd server
docker compose up -d --build
docker compose logs amherst | grep "session code"
```

Players choose **Play together**, then **Join by address**, and enter the machine's address, port 47616 and the session code.

The server and the players need games built from the same scripts, for example from the same commit; Windows, Mac and Linux builds of it match. Each build carries a stamp of them (`Assets/Editor/Coop16Stamp.cs`), which needs no Git. Rebuild the server when the players update.

## Settings

Put them in a file called `.env` next to `docker-compose.yml`.

| Name | Default | Meaning |
| --- | --- | --- |
| `AMHERST_PORT` | 47616 | UDP port on the host machine. Open it in the firewall. |
| `AMHERST_CODE` | made on first start | Six characters, A to Z and 0 to 9. Anyone who has it can join. |
| `AMHERST_PLAYERS` | 4 | 1 to 4 |
| `AMHERST_NAME` | Amherst | Name in the list of games |

The world is saved in the `world` volume. `docker compose down` keeps it, and `docker compose down -v` deletes it.

If a part of the game fails with an error, the server saves, ends the session and exits, and Docker starts it again. Players join again from the menu.

## Safety

The container runs without root rights on a read-only file system. The game accepts traffic only on its one UDP port, and drops anyone who sends bad packets or keeps guessing the code. Traffic is not encrypted, so do not reuse a password as the code. For play over the internet, a VPN such as Tailscale is safer than an open port.
