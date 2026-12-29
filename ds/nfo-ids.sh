#!/usr/bin/env bash
# Trägt IDs von Filmen und Serien, die Jellyfin zugeordnet hat, in die NFO-Dateien ein.
# Jellyfin selbst braucht dafür keine Schreibrechte. Geändert werden nur NFO-Dateien, die noch keine ID haben,
# und es kommen nur die IDs dazu. Danach sucht Jellyfin für alle nicht zugeordneten Titel ohne Sperre
# noch einmal online. Was es dabei findet, trägt der nächste Aufruf ein.
#
# Aufruf: ./nfo-ids.sh           zeigt nur, was sich ändern würde
#         ./nfo-ids.sh --write   ändert die Dateien und startet die Suche
set -euo pipefail

SERVER="http://localhost:9096"
API_KEY="HIER_API_SCHLUESSEL_EINTRAGEN"

# Derselbe Ordner, wie ihn Jellyfin im Container sieht und wie er auf der DiskStation heißt
MEDIA_JELLYFIN="/media"
MEDIA_DS="/volume1/data/media"

[[ $# -eq 0 || "$*" == "--write" ]] || { echo "Aufruf: $0 [--write]" >&2; exit 1; }

api() { curl -fsS -H "Authorization: MediaBrowser Token=\"$API_KEY\"" "$@"; }

# Gibt die NFO mit den zusätzlichen Zeilen aus. Status 3: hat schon eine ID, 4: gesperrt, 5: kein Ende gefunden
add_ids() {
  gawk -v ids="$2" -v root="$3" '
    BEGIN { RS = "^$" }
    {
      own = $0
      gsub(/<!--([^-]|-[^-])*-->/, "", own)
      # Darsteller und Sammlungen haben eigene IDs
      for (n = split("actor set", names, " "); n > 0; n--)
        while (match(own, "<" names[n] "[ >]") && (e = index(substr(own, RSTART), "</" names[n] ">")))
          own = substr(own, 1, RSTART - 1) substr(own, RSTART + e + length(names[n]) + 2)
      gsub(/<(tmdbcol|tmdbcolid|collectionnumber)>[^<]*/, "", own)
      if (own ~ /<unmatched>[ \t\r\n]*true/) exit 4
      if (own ~ /<([A-Za-z0-9_]*id)( [^>]*)?>[ \t\r\n]*[^< \t\r\n]/ || own ~ /<id [^>]*\/>/ || own ~ /(themoviedb\.org|imdb\.com|thetvdb\.com)\//) exit 3

      # userrating bleibt am Ende
      if (!match($0, "([ \t]*<userrating>[^<]*</userrating>[ \t\r\n]*)?</" root ">[^<]*$")) exit 5
      eol = /\r\n/ ? "\r\n" : "\n"
      head = substr($0, 1, RSTART - 1)
      if (head !~ /\n$/) head = head eol
      gsub(/\n/, eol, ids)
      printf "%s%s%s%s", head, ids, eol, substr($0, RSTART)
    }' "$1"
}

# Titel aus Links (NAME.link) liegen für Jellyfin außerhalb von MEDIA_JELLYFIN, ihre NFO ist die des Ziels
items() {
  api "$SERVER/Items?recursive=true&includeItemTypes=Movie,Series&enableImages=false&fields=Path,ProviderIds&sortBy=SortName&isMatched=$1" \
    | jq -r --arg media "$MEDIA_JELLYFIN/" ".Items[] | select(.Path // \"\" | startswith(\$media)) | $2"
}

new=$(mktemp)
trap 'rm -f "$new"' EXIT
found=0
missing=0

while IFS=$'\t' read -r type path ids; do
  path="$MEDIA_DS${path#"$MEDIA_JELLYFIN"}"
  if [[ ! -e "$path" ]]; then
    missing=$((missing + 1))
    example=$path
    continue
  fi

  found=$((found + 1))
  if [[ "$type" == Series ]]; then
    root=tvshow; files=("$path/tvshow.nfo")
  elif [[ -d "$path" ]]; then
    root=movie; files=("$path/$(basename "$path").nfo" "$path/movie.nfo")
  else
    root=movie; files=("${path%.*}.nfo" "$(dirname "$path")/movie.nfo")
  fi

  for nfo in "${files[@]}"; do
    [[ -f "$nfo" ]] || continue
    status=0
    add_ids "$nfo" "$(tr '|' '\n' <<<"$ids")" "$root" >"$new" || status=$?
    case $status in
      0) diff -u --label "$nfo" --label "$nfo" "$nfo" "$new" || true
         if [[ $# -gt 0 ]]; then cat "$new" >"$nfo"; fi ;;
      3) ;;
      4) echo "In Jellyfin zugeordnet, aber in der NFO gesperrt: $nfo" >&2 ;;
      *) echo "Nicht geändert, weil </$root> fehlt oder nicht am Ende steht: $nfo" >&2 ;;
    esac
    break
  done
done < <(items true '
  .Type as $type
  | [.Type, .Path, ([.ProviderIds | to_entries[]
      | select(.key != "TmdbCollection" and (.value // "") != "")
      | (if .key == "Imdb" and $type == "Series" then "imdb_id" else (.key | ascii_downcase) + "id" end) as $name
      | "  <\($name)>\(.value | @html)</\($name)>"] | join("|"))]
  | join("\t")')

if [[ $missing -gt 0 ]]; then
  echo "$missing Titel gibt es auf der DiskStation nicht, zum Beispiel $example" >&2
fi
if [[ $found -eq 0 ]]; then
  echo "Keine zugeordneten Titel gefunden. Stimmen MEDIA_JELLYFIN und MEDIA_DS?" >&2
  exit 1
fi

if [[ $# -gt 0 ]]; then
  count=0
  while read -r id; do
    api -X POST "$SERVER/Items/$id/Refresh?metadataRefreshMode=FullRefresh&imageRefreshMode=FullRefresh"
    count=$((count + 1))
  done < <(items false 'select(.IsUnmatched != true) | .Id')
  echo "Suche für $count nicht zugeordnete Titel gestartet."
fi
