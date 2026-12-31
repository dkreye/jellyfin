#!/usr/bin/env bash
# Findet Film-NFO, deren Erscheinungsdatum nicht zum Jahr passt, weil es aus der Videodatei stammt.
# Beispiel: <year>1989</year>, aber <premiered>2026-06-15</premiered>
#
# Aufruf: nfo_falsches_datum.sh MODUS ORDNER...
#
#   dry-run      zeigt die betroffenen Dateien nur an
#   delete-date  entfernt dort <premiered> und <releasedate>
#
# Bis zu ein Jahr Abweichung gilt als richtig. Unterordner werden mit durchsucht.

mode=$1
case "$mode" in
    dry-run|delete-date) shift ;;
    *) sed -n '2,10s/^# \{0,1\}//p' "$0"; exit 1 ;;
esac
[ $# -eq 0 ] && { echo "Es fehlt der Ordner." >&2; exit 1; }

list=$(mktemp) || exit 1
tmp=$(mktemp) || exit 1
trap 'rm -f "$list" "$tmp"' EXIT

find "$@" \( -name '@eaDir' -o -name '#recycle' -o -name '.git' \) -prune -o -type f -iname '*.nfo' -print0 > "$list"

files=0
hits=0
while IFS= read -r -d '' f; do
    files=$((files + 1))
    grep -q '<movie' "$f" || continue
    year=$(sed -n 's|.*<year>[[:space:]]*\([0-9]\{4\}\)[[:space:]]*</year>.*|\1|p' "$f" | head -n 1)
    [ -n "$year" ] || continue

    wrong=''
    for date in $(sed -n 's#.*<\(premiered\|releasedate\)>[[:space:]]*\([0-9]\{4\}-[0-9][0-9]-[0-9][0-9]\).*#\2#p' "$f" | sort -u); do
        diff=$((10#${date%%-*} - 10#$year))
        [ ${diff#-} -gt 1 ] && wrong="$wrong $date"
    done
    [ -n "$wrong" ] || continue
    hits=$((hits + 1))

    if [ "$mode" = delete-date ]; then
        cp "$f" "$tmp"
        for date in $wrong; do
            sed -e "/^[[:space:]]*<\(premiered\|releasedate\)>[[:space:]]*$date[^<]*<\/\(premiered\|releasedate\)>[[:space:]]*\$/d" "$tmp" > "$tmp.neu" && mv "$tmp.neu" "$tmp"
        done
        if cmp -s "$tmp" "$f"; then
            echo "UNVERÄNDERT  $year ->$wrong  $f"
        elif cat "$tmp" > "$f"; then
            echo "ENTFERNT     $year ->$wrong  $f"
        else
            echo "FEHLER       $f"
        fi
    else
        echo "FALSCH       $year ->$wrong  $f"
    fi
done < "$list"

echo "$files NFO-Dateien durchsucht, $hits mit falschem Datum"
