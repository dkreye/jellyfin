import os,subprocess,sys
root=sys.argv[1]
os.makedirs(root,exist_ok=True)
subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error','-f','lavfi','-i','testsrc=s=640x360:d=1','-c:v','libx264','-y','/o/src.mkv'])
def v(p): os.makedirs(os.path.dirname(root+'/'+p),exist_ok=True); os.link(root+'/src.mkv',root+'/'+p)
def w(p,t): open(root+'/'+p,'w').write(t)
v('Filme/Edit (2001)/Edit (2001).mkv'); v('Filme/Alien (1979)/Alien (1979).mkv'); v('Filme/Neu/Neu.mkv'); v('Serien/Firefly/Season 01/Firefly S01E01.mkv')
w('Filme/Edit (2001)/Edit (2001).nfo',"""<?xml version="1.0" encoding="UTF-8"?>
<movie>
    <!-- von Hand -->
    <title>Alter Titel</title>
    <plot>Handlung</plot>
    <genre>Drama</genre>
    <genre>Krimi</genre>
    <set>Favoriten</set>
    <eigenes>bleibt</eigenes>
    <uniqueid type="tmdb">603</uniqueid>
    <actor>
        <name>Anna Beispiel</name>
        <role>Eva</role>
        <order>0</order>
    </actor>
</movie>
""")
w('Filme/Alien (1979)/movie.nfo',"""<?xml version="1.0" encoding="UTF-8"?>
<movie>
  <!-- von Hand -->
  <title>Falscher Film</title>
  <sorttitle>Falsch 1</sorttitle>
  <plot>Falsche Handlung</plot>
  <year>1977</year>
  <set><name>Favoriten</name></set>
  <tag>alter-Tag</tag>
  <edition>Director's Cut</edition>
  <userrating>9</userrating>
  <eigenes>bleibt</eigenes>
  <uniqueid type="tmdb" default="true">11</uniqueid>
</movie>
https://www.themoviedb.org/movie/11
""")
w('Serien/Firefly/tvshow.nfo',"<tvshow>\n  <title>Firefly</title>\n  <tmdbid>1437</tmdbid>\n  <eigenes>bleibt</eigenes>\n</tvshow>\n")
w('Serien/Firefly/Season 01/Firefly S01E01.nfo',"<episodedetails>\n  <title>Meine Folge</title>\n  <season>1</season>\n  <episode>1</episode>\n  <eigenes>bleibt</eigenes>\n</episodedetails>\n")
os.system('chmod -R a+rwX '+root)
