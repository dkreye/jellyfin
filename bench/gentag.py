import os, random, sys, subprocess
random.seed(1); root=sys.argv[1]
os.makedirs(root,exist_ok=True)
src=root+'/src.mkv'
subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error','-f','lavfi','-i','testsrc=s=640x360:d=1','-f','lavfi','-i','sine=d=1','-f','lavfi','-i','sine=d=1','-c:v','libx264','-c:a','aac','-map','0','-map','1','-map','2','-y','/o/src.mkv'])
subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error','-f','lavfi','-i','color=c=blue:s=300x450','-frames:v','1','-y','/o/p.jpg'])
people=['Person %d'%i for i in range(9000)]
genres=['Drama','Comedy','Action','Horror','Thriller','Crime','SciFi','Western']
def actors(n): return ''.join('<actor><name>%s</name><role>R</role><type>Actor</type></actor>'%p for p in random.sample(people,n))+'<director>%s</director>'%random.choice(people)
def put(d,name,xml):
    os.makedirs(d,exist_ok=True); os.link(src,d+'/'+name+'.mkv'); open(d+'/'+name+'.nfo','w').write(xml); 
def tags(i): return ''.join('<tag>%s</tag>'%t for t in ['egal']+(['fav-Alle'] if i<2500 else [])+(['fav-Zoe'] if i%5==0 else [])+(['topic-Klein'] if i%500==0 else [])+(['topic-Einzeln'] if i==7 else [])+(['topic-Jörg: Über/Unter?'] if i%700==0 else []))
def movie(lib,i,sets,edition=''):
    y=1950+i%75; t='Film %05d'%i; n='%s (%d)%s'%(t,y,edition and ' {edition-%s}'%edition)
    d='%s/%s/%s/%s'%(root,lib,'ABCDEFGHIJ'[i%10],n)
    put(d,n,'<movie><title>%s</title><year>%d</year><plot>%s</plot><uniqueid type="imdb">tt%07d</uniqueid>%s%s%s%s<dateadded>20%02d-01-01 10:00:00</dateadded></movie>'%(t,y,'Lorem ipsum '*30,i+1,''.join('<genre>%s</genre>'%g for g in random.sample(genres,3)),''.join('<set>%s</set>'%s for s in sets),tags(i),actors(25),10+i%16))
    os.link(root+'/p.jpg',d+'/poster.jpg')
sets=['Sammlung %03d'%i for i in range(400)]
for i in range(3000): movie('Filme',i,random.sample(sets,random.choice([0,0,1,2])))
for i in range(600): movie('Kurzfilme',10000+i,random.sample(sets,random.choice([0,0,1])))
for i in range(400): movie('Fan-Edits',i,random.sample(sets,1),'Fan %d'%i)
for s in range(60):
    t='Serie %03d'%s; d='%s/Serien/%s'%(root,t); os.makedirs(d)
    open(d+'/tvshow.nfo','w').write('<tvshow><title>%s</title><plot>x</plot><tag>topic-Serien</tag><tag>fav-Zoe</tag><uniqueid type="tvdb">%d</uniqueid>%s</tvshow>'%(t,s+1000,actors(15)))
    os.link(root+'/p.jpg',d+'/poster.jpg')
    for se in (1,2,3):
        for e in range(1,9):
            put(d+'/Season %02d'%se,'%s S%02dE%02d'%(t,se,e),'<episodedetails><title>F %d</title><season>%d</season><episode>%d</episode>%s</episodedetails>'%(e,se,e,actors(5)))
