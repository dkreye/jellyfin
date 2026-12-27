# Official image with the server binaries replaced by this fork's build and the web client of the jellyfin-web fork (ffmpeg stays as it is)
ARG JELLYFIN_VERSION
FROM jellyfin/jellyfin:${JELLYFIN_VERSION}
COPY server/ /jellyfin/
RUN rm -rf /jellyfin/jellyfin-web
COPY web/ /jellyfin/jellyfin-web/
# ghcr.io links the package to this repository; the inherited label points to jellyfin-packaging
LABEL org.opencontainers.image.source="https://github.com/dkreye/jellyfin"
