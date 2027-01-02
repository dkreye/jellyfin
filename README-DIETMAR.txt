Jellyfin+ (Server)
==================

Fork von https://github.com/jellyfin/jellyfin, Basis 12.4
Branch: jellyfin-plus (master bleibt eine Kopie des Originals)
Dazu gehören die Weboberfläche (dkreye/jellyfin-web), das Plugin
ThePornDB (dkreye/Jellyfin.Plugin.ThePornDB) und Plezy+ (dkreye/plezy).


INSTALLATION
------------

Image:  ghcr.io/dkreye/jellyfin:12.4-plus   (nur x86-64)

Es ersetzt das Image jellyfin/jellyfin:12.4 und enthält die passende
Weboberfläche. Vor dem Umstieg /config sichern.

docker-compose.yml, Pfade und Port anpassen:

  services:
    jellyfin:
      image: ghcr.io/dkreye/jellyfin:12.4-plus
      container_name: jellyfin
      restart: unless-stopped
      ports:
        - "9096:8096"
      environment:
        - JELLYFIN_MDBLIST_APIKEY=...
        - JELLYFIN_COLLECTIONS_PATH=/media/Collections
        - JELLYFIN_OUTPUT_DIR=/output
      volumes:
        - /volume1/docker/jellyfin/config:/config
        - /volume1/docker/jellyfin/cache:/cache
        - /volume1/docker/jellyfin/output:/output
        - /volume1/data/media:/media:ro
        - /volume1/data/media/Movies/inbox:/media/Movies/inbox

Start und Aktualisierung:

  docker compose pull && docker compose up -d

Umgebungsvariablen (alle optional):

  JELLYFIN_MDBLIST_APIKEY    API-Schlüssel von mdblist.com für die
                             Bewertungen von IMDb und Rotten Tomatoes.
                             Ohne ihn werden keine abgerufen.
  JELLYFIN_COLLECTIONS_PATH  Ordner mit einem Unterordner je Sammlung,
                             darin poster.jpg, fanart.jpg und
                             collection.nfo (<sorttitle>, <plot>).
  JELLYFIN_OUTPUT_DIR        Ausgangsordner für geänderte NFO-Dateien
                             und ergänzte Bilder schreibgeschützter
                             Medien. Er muss vorhanden und beschreibbar
                             sein.

Einstellungen je Bibliothek:

  Metadatenspeicher: Nfo     Voraussetzung dafür, dass NFO-Dateien
                             geschrieben werden
  Automatisch zu Sammlung    Betrifft nur Sammlungen von TMDb, <set>
  hinzufügen                 aus der NFO gilt immer
  Sammlungen erst ab dieser  Vorgabe 2, gilt für NFO, TMDb und Plugins
  Anzahl von Titeln anlegen

Aufgaben (Dashboard -> Geplante Aufgaben):

  MDBList: Bewertungen abrufen   täglich 5 Uhr, höchstens 800 Abfragen

Image bauen: Jeder Push auf jellyfin-plus startet den Workflow
"Jellyfin+". Nur wenn alle Tests grün sind, entsteht ein neues Image.
Die Weboberfläche kommt dabei aus dkreye/jellyfin-web, jellyfin-plus.
Nach Änderungen nur dort den Workflow von Hand starten.


ANPASSUNGEN IM FORK
-------------------

Editionen
- <edition> der NFO oder {edition-X} im Dateinamen, für Filme und Serien.
- Ein Titel kennt seine anderen Editionen (Anzeige in Plezy+). Das sind
  die Titel derselben Bibliothek mit gleicher TMDb-, IMDb- oder TVDB-ID.
- Extras gehören zum Film: Jede Edition zeigt die Extras aller Editionen.
  In Ordnern mit mehreren Editionen sucht Jellyfin keine Extras.

Mehrteilige Videos (Name - pt1.mkv, Name - pt2.mkv)
- Laufzeit, "Weiterschauen" und "Gesehen" gelten für alle Teile zusammen.
  Auch der Fortschritt in einem weiteren Teil zählt für den Titel.
- NFO und Bilder gibt es nur für den ersten Teil.

Bewertungen
- Eigene Bewertung je Benutzer von 0 bis 10.
- <userrating> der NFO als eigene Quelle, für alle Benutzer gleich.
- IMDb, Rotten Tomatoes Kritiker und Publikum über MDBList.
- Sortieren und Filtern nach eigener und nach NFO-Bewertung.

Sammlungen
- Jedes <set> der NFO bildet eine Sammlung, auch bei Serien. Eine TMDb-ID
  steht als Attribut: <set tmdbcolid="5">. Nach Namen wird nicht gesucht.
- Tags bilden Sammlungen: fav-NAME -> "Favoriten von NAME",
  topic-NAME -> "NAME". Sie stehen vor den übrigen.
- Zu kleine Sammlungen werden beim Scan entfernt, außer sie wurden nur
  von Hand angelegt.
- Cover und Sortiername aus dem Ordner der Sammlung, sonst eine Collage
  des Inhalts und der Sortiername eines Films.
- Reihen im Querformat zeigen den Hintergrund der Sammlung. Hat sie
  keinen, entsteht auch dafür eine Collage (drei Poster nebeneinander).
- Innerhalb einer Bibliothek zeigt eine Sammlung nur deren Titel.
- Erscheinungsdatum und Jahr sind immer die ihres frühesten Titels. Jeder
  Scan gleicht sie ab, außer bei gesperrten Sammlungen.

NFO-Dateien
- Jeder Titel bekommt eine NFO, auch ohne Treffer und auch beim einfachen
  Scan. Fehlt sie, legt der nächste Scan sie an. Ausnahmen: Der Ordner ist
  schreibgeschützt, oder eine Meta-DB war nicht erreichbar.
- Vorhandene NFO haben Vorrang. Geändert werden sie beim Bearbeiten,
  Identifizieren und Aufheben der Zuordnung. Ein automatischer Treffer
  trägt nur nach, was fehlt.
- Ermittelt Jellyfin online Angaben, die in der NFO fehlen, trägt es sie
  dort nach: IDs, Sammlung und alle Angaben zum Titel. Was schon darin
  steht, bleibt. Nur Tags, Studios und Länder werden um weitere ergänzt.
- Fehlt ein Eintrag in der NFO, bleibt der gespeicherte Wert. Ein leerer
  Eintrag wie <plot></plot> heißt leer: Der gespeicherte Wert verschwindet
  und wird auch nicht online ergänzt. Gilt für plot, tagline, genre, tag,
  studio, country, premiered, mpaa, customrating, originaltitle, trailer,
  actor, director und writer.
- Geändert werden nur die betroffenen Einträge. Reihenfolge, Kommentare,
  Einrückung, CDATA und unbekannte Einträge bleiben. <userrating> bleibt
  am Ende.
- Identifizieren ersetzt alle Angaben zum Titel, aber nicht <edition>,
  <userrating> und eigene <set>.
- Ein Scan liest jede NFO neu, deren Änderungszeit eine andere ist als
  beim letzten Lesen, auch eine ältere, zum Beispiel nach rsync oder mv.
- Jeder Scan und jede Aktualisierung übernimmt zuerst den Inhalt der NFO,
  auch bei gesperrten Titeln und Feldern. Erst danach kommen je nach
  Variante Online-Daten dazu.
- Lässt sich eine NFO nicht ändern (auch nicht als Kopie im
  Ausgangsordner), ändert Jellyfin nur, was nicht darin steht. Bearbeiten
  eines Eintrags der NFO, Identifizieren und Aufheben der Zuordnung werden
  mit einer Meldung abgelehnt, automatisch wird keine ID vergeben.
- Das Erscheinungsdatum kommt immer aus der NFO, sonst aus der Meta-DB,
  auch bei "Nach fehlenden Metadaten suchen".
- Der Titel aus einem Ordnernamen ist bei Filmen wie bei Serien ohne Jahr
  und Zusätze: "Name (2011) {tmdb-5}" wird zu "Name".
- Titel und Jahr aus dem Dateisystem bleiben, wenn weder NFO noch
  Meta-DB etwas dazu liefern.
- Aus der Videodatei kommt bei Filmen, Episoden und Extras nur
  Technisches (Laufzeit, Spuren, Kapitel). Ausnahmen sind der Titel und
  die Folgennummern, wenn der jeweilige Schalter "Eingebettete ..." der
  Bibliothek an ist. Bei Heim- und Musikvideos zählen weiter alle Tags.
- Jahr und Datum von Heim- und Musikvideos kommen aus der NFO, sonst aus
  Klammern im Dateinamen, sonst aus der Videodatei:
    Strandurlaub (2006).mkv             nur Jahr, kein Datum
    Strandurlaub (2006-07-15).mkv       Jahr und Datum
    Strandurlaub (15.07.2006).mkv       Jahr und Datum
  Nach dem Ändern alter Namen oder bei falschem altem Datum hilft
  "Alle Metadaten ersetzen".
- Fehlt <sorttitle>, wird beim Schreiben der Titel ohne Artikel ergänzt.
- Fehlt bei TMDb die Beschreibung oder der Werbespruch in der Sprache der
  Bibliothek, kommt der englische Text. Er steht danach in der NFO und
  bleibt, auch wenn es später einen übersetzten gibt.

Zuordnung (Fix)
- Automatisch zählen nur sichere Treffer von TMDb und OMDb: gleicher
  Titel wie Ordner oder Datei, Jahr auf eins genau. Bei Serien ohne Jahr
  muss der Titel eindeutig sein.
- "Zuordnung aufheben" entfernt IDs, Online-Angaben und Online-Bilder und
  sperrt den Titel mit <lockdata>true</lockdata>, bei Serien auch die
  Staffeln und Episoden. Danach suchen weder Scans noch Aktualisierungen.
  Frei wird der Titel durch Identifizieren oder <lockdata>false</lockdata>
  in der NFO.
- Gesperrt ohne ID heißt also: nicht zugeordnet und nicht suchen. Gesperrt
  mit ID schützt die Zuordnung, Identifizieren und Aufheben werden dann
  abgelehnt.
- Gibt es eine NFO, entscheidet sie über IDs und <lockdata>. Eine ID, die
  dort fehlt, hat auch Jellyfin nicht. Fehlen dort alle oder
  steht eine andere darin, gilt der Titel beim nächsten Einlesen als nie
  zugeordnet und wird neu gesucht. Es genügt also, die ID oder die Kopie
  im Ausgangsordner zu löschen. Dateien neben den Medien und im
  Ausgangsordner löscht Jellyfin dabei nicht, auch keine Bilder.
- Eine neue ID in der NFO holt beim nächsten Scan die Online-Daten.

Bilder
- Übliche Namen: poster.jpg, fanart.jpg, clearlogo.png, DATEINAME.nfo.
- Bilder aus dem internen Ordner kommen beim Aktualisieren neben den
  Film, wenn die Bibliothek dort speichert.
- Cover von Ordnern als 2x2-Collage des Inhalts.

Ausgangsordner für schreibgeschützte Medien (JELLYFIN_OUTPUT_DIR)
- Geänderte NFO-Dateien und ergänzte Bilder liegen dort unter ihrem
  vollen Pfad und gelten statt der Originale. Neue NFO-Dateien entstehen
  dort nicht.
- Übernehmen: Dateien über die Originale verschieben, danach die
  Bibliothek scannen.
- Die NFO dort lassen sich bearbeiten oder löschen. Nach dem nächsten
  Scan gilt der neue Stand oder wieder das Original.
- Bilder aus dem internen Ordner kommen beim Aktualisieren dorthin.
- "Zuordnung aufheben" löscht die Bilder dort, nicht die Originale.

Links auf Filme und Extras
- Textdatei NAME.link steht für die Datei oder den Ordner NAME an einer
  anderen Stelle einer Film-Bibliothek. Inhalt: das Ende des Zielpfads
  oder ein Pfad ab ./ oder ../, leer = Suche nach NAME.
- Löschen in Jellyfin entfernt nur den Link.

Filter (Weboberfläche und Plezy+)
- Zugeordnet, Duplikate, Auflösung, Dynamikumfang, mit/ohne Edition,
  mit/ohne Studio, Freitext in Edition, Markierungen, Studios und
  Beschreibung.

Weiterschauen
- "Aus Weiterschauen entfernen" (Plezy+): Der Titel fehlt dort und in
  "Als Nächstes", bis er wieder abgespielt wird. Die Stelle zum
  Fortsetzen bleibt. Bei einer Folge gilt es für die ganze Serie.

Audio und Untertitel
- Gemerkt wird nur, was von der automatischen Wahl abweicht. Bei Serien
  gilt es für alle Folgen.

Bücher
- Ein Verzeichnis mit einem einzigen Buch bleibt ein Verzeichnis.
