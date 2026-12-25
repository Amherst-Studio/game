# The Amherst co-op server. Build it from the folder that BuildServer.Linux writes,
# which holds this file next to game/. See README.md.
FROM debian:bookworm-slim

RUN apt-get update \
 && apt-get install -y --no-install-recommends ca-certificates libstdc++6 tini \
 && rm -rf /var/lib/apt/lists/* \
 && useradd --uid 10001 --home-dir /data --no-create-home --shell /usr/sbin/nologin amherst \
 && mkdir -p /data && chown amherst /data

COPY --chmod=755 entrypoint.sh /usr/local/bin/amherst-server
COPY --chmod=755 game/ /opt/amherst/

# Unity keeps its saves under HOME.
ENV HOME=/data AMHERST_PORT=47616 AMHERST_PLAYERS=4 AMHERST_NAME="Amherst" AMHERST_CODE=""
USER amherst
WORKDIR /data
VOLUME /data
EXPOSE 47616/udp

# The server touches this file every few seconds while its world runs.
HEALTHCHECK --interval=30s --timeout=5s --start-period=180s --retries=3 \
  CMD test -n "$(find /tmp/amherst.alive -mmin -1 2>/dev/null)"

ENTRYPOINT ["/usr/bin/tini", "--", "/usr/local/bin/amherst-server"]
