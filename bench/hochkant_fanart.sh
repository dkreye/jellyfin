#!/usr/bin/env bash
# Findet Hintergrundbilder im Hochformat (Cover, die als Fanart gespeichert wurden).
#
# Aufruf: hochkant_fanart.sh MODUS ORDNER...
#
#   dry-run  zeigt die betroffenen Dateien mit Größe und Dateidatum nur an
#   delete   löscht sie
#
# Geprüft werden fanart*, *-fanart*, backdrop* und alles in extrafanart (jpg, jpeg, png).
# Unterordner werden mit durchsucht. Quadratische Bilder gelten wie beim Plugin als Hochformat.

mode=$1
case "$mode" in
    dry-run|delete) shift ;;
    *) sed -n '2,11s/^# \{0,1\}//p' "$0"; exit 1 ;;
esac
[ $# -eq 0 ] && { echo "Es fehlt der Ordner." >&2; exit 1; }
for dir in "$@"; do
    [ -d "$dir" ] || { echo "Kein Ordner: $dir" >&2; exit 1; }
done

# Gibt "Breite Höhe" aus dem Kopf einer JPEG- oder PNG-Datei aus
size() {
    head -c 2000000 "$1" | od -An -v -tu1 | awk '
        { for (i = 1; i <= NF; i++) b[n++] = $i }
        n > 200000 && !done { done = 1; if (find()) exit }
        END { if (!found) find() }
        function find(   p, m) {
            if (b[0] == 137 && b[1] == 80) {
                print (b[16] * 256 + b[17]) * 65536 + b[18] * 256 + b[19], (b[20] * 256 + b[21]) * 65536 + b[22] * 256 + b[23]
                return found = 1
            }
            if (b[0] != 255 || b[1] != 216) return 0
            p = 2
            while (p + 8 < n) {
                if (b[p] != 255) return 0
                m = b[p + 1]
                if (m == 255) { p++; continue }
                if (m >= 192 && m <= 207 && m != 196 && m != 200 && m != 204) {
                    print b[p + 7] * 256 + b[p + 8], b[p + 5] * 256 + b[p + 6]
                    return found = 1
                }
                p += 2 + b[p + 2] * 256 + b[p + 3]
            }
            return 0
        }'
}

list=$(mktemp) || exit 1
trap 'rm -f "$list"' EXIT

find "$@" \( -name '@eaDir' -o -name '#recycle' \) -prune -o -type f \
    \( -iname '*.jpg' -o -iname '*.jpeg' -o -iname '*.png' \) \
    \( -iname 'fanart*' -o -iname '*-fanart*' -o -iname 'backdrop*' -o -ipath '*/extrafanart/*' \) -print0 > "$list"

files=0
hits=0
unknown=0
while IFS= read -r -d '' f; do
    files=$((files + 1))
    read -r w h <<< "$(size "$f")"
    if [ -z "$w" ] || [ -z "$h" ]; then
        unknown=$((unknown + 1))
        echo "UNBEKANNT  $f"
        continue
    fi
    [ "$w" -gt "$h" ] && continue

    hits=$((hits + 1))
    info="${w}x$h  $(date -r "$f" '+%d.%m.%Y %H:%M')  $f"
    if [ "$mode" = dry-run ]; then
        echo "HOCHKANT   $info"
    elif rm -f -- "$f"; then
        echo "GELÖSCHT   $info"
    else
        echo "FEHLER     $info"
    fi
done < "$list"

echo "$files Hintergrundbilder geprüft, $hits im Hochformat, $unknown nicht lesbar"
