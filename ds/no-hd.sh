#!/usr/bin/env bash
# Listet alle Einträge einer Jellyfin-Bibliothek, von denen es keine Version in 1080 oder besser gibt.
# Es zählt dieselbe Einteilung wie beim Filter "Auflösung" von Jellyfin+, 1920x800 ist also 1080.
#
# Aufruf: ./no-hd.sh "Filme"
set -euo pipefail

SERVER="http://localhost:9096"
API_KEY="HIER_API_SCHLUESSEL_EINTRAGEN"

LIBRARY="${1:?Aufruf: $0 BIBLIOTHEK}"

api() { curl -fsS -H "Authorization: MediaBrowser Token=\"$API_KEY\"" "$SERVER$1"; }

folders=$(api /Library/VirtualFolders)
id=$(jq -r --arg name "$LIBRARY" '.[] | select(.Name == $name) | .ItemId' <<<"$folders")
if [[ -z "$id" ]]; then
  echo "Bibliothek \"$LIBRARY\" nicht gefunden. Vorhanden:" >&2
  jq -r '.[].Name' <<<"$folders" >&2
  exit 1
fi

api "/Items?parentId=$id&recursive=true&enableImages=false&includeItemTypes=Movie,Episode,Video,MusicVideo&resolutions=480,576,720&fields=Path&sortBy=SeriesSortName,ParentIndexNumber,IndexNumber,SortName" \
  | jq -r '.Items[] | select(.LocationType != "Virtual") | .Path'
