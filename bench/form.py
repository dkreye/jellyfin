exec(open('bench/out.py').read().split("scan(); out('Scan'); files('Scan')")[0])
import difflib
N='''<?xml version="1.0" encoding="utf-8" standalone="yes"?>
<movie>
  <title>Eigener &quot;Film&quot;</title>
  <originaltitle>Own Film</originaltitle>
  <sorttitle>Own Film</sorttitle>
  <plot><![CDATA[🎬 Director's Cut (2001)

Ein Mann & seine <Uhr>.

📌\u00a0Remake von X.]]></plot><!--added-->
  <set><name>Reihe</name></set><tagline/>
  <tag>flag-NoGerman</tag><!--added-->
  <!-- Themen -->
  <tag>topic-Schach</tag><!--added-->
  <genre>Drama</genre>
  <eigenes a='1'/>
  <edition>Director's Cut</edition>
  <userrating>8</userrating>
</movie>
'''
p='/b/ro/Filme/Eigener Film (2001)/Eigener Film (2001).nfo'; open(p,'w').write(N); q=O+'/ro/'+p[6:]
scan(); i=find('Filme/Eigener')['Id']; print('ST vorher in Ausgang',os.path.exists(q))
def diff(w):
    print('ST DIFF',w,'| Original gleich',open(p).read()==N)
    for z in difflib.unified_diff(N.splitlines(),open(q).read().splitlines(),lineterm='',n=0): print('ST   ',z)
o=c('GET',f'/Users/{U}/Items/{i}')['Overview']; edit(i,Overview=o.replace('Ein Mann','Eine Frau')); diff('Plot')
edit(i,Genres=['Drama','Krimi']); diff('dazu Genre'); edit(i,Tags=['topic-Schach']); diff('dazu Tag weg'); edit(i,Tags=['topic-Schach','fav-Ulli'],ProductionYear=2001); diff('dazu Tag und Jahr neu')
print('ST DATEI'); [print('ST   ',z) for z in open(q).read().splitlines()]
