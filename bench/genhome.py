import os,subprocess,sys
root=sys.argv[1]
os.makedirs(root,exist_ok=True)
subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error','-f','lavfi','-i','testsrc=s=640x360:d=1','-c:v','libx264','-y','/o/src.mkv'])
def v(p): os.makedirs(os.path.dirname(root+'/'+p),exist_ok=True); os.link(root+'/src.mkv',root+'/'+p)
def w(p,t): open(root+'/'+p,'w').write(t)
for n,i in (('303 (2018)','501170'),):
    v('Filme/'+n+'/'+n+'.mkv'); w('Filme/'+n+'/'+n+'.nfo','<movie>\n  <title>'+n+'</title>\n  <uniqueid type="tmdb">'+i+'</uniqueid>\n  <set>\n    <name>303</name>\n  </set>\n</movie>\n')
v('Filme/303 Zwei (2019)/303 Zwei (2019).mkv'); w('Filme/303 Zwei (2019)/303 Zwei (2019).nfo','<movie>\n  <title>303 Zwei</title>\n  <uniqueid type="tmdb">604</uniqueid>\n  <set>\n    <name>303</name>\n  </set>\n</movie>\n')
v('Filme/Matrix (1999)/Matrix (1999).mkv'); v('Filme/Bilder (2003)/Bilder (2003).mkv'); v('Filme/Ui (2005)/Ui (2005).mkv')
v('Filme/Hand (2001)/Hand (2001) {edition-Meine}.mkv'); w('Filme/Hand (2001)/Hand (2001) {edition-Meine}.nfo','<movie>\n  <!-- von Hand -->\n  <title>Mein Urlaub</title>\n  <plot>Selbst geschrieben</plot>\n  <genre>Eigenes</genre>\n  <genre>Action</genre>\n  <tag>topic-Urlaub</tag>\n  <userrating>8</userrating>\n  <uniqueid type="tmdb">603</uniqueid>\n</movie>\n')
v('Serien/Firefly/Season 01/Firefly S01E01.mkv'); v('Serien/Firefly/Season 01/Firefly S01E02.mkv')
v('Filme/Plugin (1999)/Plugin (1999).mkv'); w('Filme/Plugin (1999)/movie.nfo','<movie>\\n  <title>Matrix</title>\\n  <year>1999</year>\\n  <genre>Action</genre>\\n  <uniqueid type="tmdb">603</uniqueid>\\n  <theporndbid>9</theporndbid>\\n</movie>\\n')
w('Serien/Firefly/Season 01/Firefly S01E02.nfo','<episodedetails>\n  <title>Meine Folge</title>\n  <season>1</season>\n  <episode>2</episode>\n</episodedetails>\n')
os.system('chmod -R a+rwX '+root)
