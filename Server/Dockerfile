# The Amherst co-op server. Build it from the folder that BuildServer.Linux writes,
# which holds this file next to game/. See README.md.
FROM debian:bookworm-slim@sha256:8fc23199a66929a35c183c2592c022cd5a99f07fd512fc0e1b9cee4b7329fe2c

RUN apt-get update \
 && apt-get install -y --no-install-recommends ca-certificates libstdc++6 tini \
 && rm -rf /var/lib/apt/lists/* \
 && groupadd --gid 10001 amherst \
 && useradd --uid 10001 --gid 10001 --home-dir /data --no-create-home --shell /usr/sbin/nologin amherst \
 && install -d -o amherst -g amherst -m 0700 /data

COPY --chmod=755 entrypoint.sh /usr/local/bin/amherst-server
COPY --chmod=u=rwX,go=rX game/ /opt/amherst/
RUN chmod 755 /opt/amherst/AmherstServer.x86_64

# Unity keeps its saves under HOME.
ENV HOME=/data AMHERST_PORT=47616 AMHERST_PLAYERS=4 AMHERST_NAME="Amherst"
USER 10001:10001
WORKDIR /data
VOLUME /data
EXPOSE 47616/udp

# Look for progress across two samples even when the wall clock changes.
HEALTHCHECK --interval=30s --timeout=12s --start-period=180s --retries=3 \
  CMD first=$(cat /tmp/amherst.alive) && test -n "$first" && sleep 8 \
   && last=$(cat /tmp/amherst.alive) && test -n "$last" && test "$first" != "$last"

ENTRYPOINT ["/usr/bin/tini", "--", "/usr/local/bin/amherst-server"]
