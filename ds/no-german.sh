#!/usr/bin/env bash
# Listet alle Einträge einer Jellyfin-Bibliothek ohne deutsche Tonspur und ohne Stummfilmspur (zxx).
# Alle Versionen eines Eintrags zählen zusammen, Audiokommentare zählen nicht.
# Einträge mit dem Tag flag-NoGerman fehlen in der Liste, bei Folgen genügt der Tag an der Serie.
#
# Aufruf: ./no-german.sh "Filme"
set -euo pipefail

SERVER="http://localhost:9096"
API_KEY="HIER_API_SCHLUESSEL_EINTRAGEN"
TAG="flag-NoGerman"

LIBRARY="${1:?Aufruf: $0 BIBLIOTHEK}"

api() { curl -fsS -H "Authorization: MediaBrowser Token=\"$API_KEY\"" "$SERVER$1"; }

folders=$(api /Library/VirtualFolders)
id=$(jq -r --arg name "$LIBRARY" '.[] | select(.Name == $name) | .ItemId' <<<"$folders")
if [[ -z "$id" ]]; then
  echo "Bibliothek \"$LIBRARY\" nicht gefunden. Vorhanden:" >&2
  jq -r '.[].Name' <<<"$folders" >&2
  exit 1
fi

query="/Items?parentId=$id&recursive=true&enableImages=false"
series=$(api "$query&includeItemTypes=Series&fields=Tags" \
  | jq -c --arg tag "$TAG" '[.Items[] | select(any(.Tags[]?; . == $tag)) | .Id]')

api "$query&includeItemTypes=Movie,Episode,Video,MusicVideo&fields=Tags,Path,MediaSources&sortBy=SeriesSortName,ParentIndexNumber,IndexNumber,SortName" \
  | jq -r --arg tag "$TAG" --argjson series "$series" '
      .Items[]
      | select(.LocationType != "Virtual")
      | select(any(.Tags[]?; . == $tag) or (.SeriesId as $s | any($series[]; . == $s)) | not)
      | select(any(.MediaSources[]?.MediaStreams[]?;
          .Type == "Audio"
          and (.Title // "" | test("^(commentary|kommentar|audiokommentar)"; "i") | not)
          and (.Language // "" | test("^(ger|deu|de|de-.*|zxx)$"; "i"))) | not)
      | .Path'
