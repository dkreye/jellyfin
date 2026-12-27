import os,subprocess,sys,json
root=sys.argv[1]; step=int(sys.argv[2])
def ff(*a): subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error',*a])
def movie(i,sets,broken=False):
    n='Film %d (200%d)'%(i,i); d='%s/Filme/%s'%(root,n); os.makedirs(d,exist_ok=True)
    open(d+'/'+n+'.nfo','w').write('<movie><title>Film %d</title>%s<year>200%d</year>%s</movie>'%(i,'<plot>' if broken else '',i,''.join('<set>%s</set>'%s for s in sets))); return d+'/'+n
def show(sets):
    d=root+'/Serien/Serie'; os.makedirs(d+'/Season 01',exist_ok=True)
    open(d+'/tvshow.nfo','w').write('<tvshow><title>Serie</title>%s</tvshow>'%''.join('<set>%s</set>'%s for s in sets)); return d
if step==1:
    os.makedirs(root,exist_ok=True)
    ff('-f','lavfi','-i','testsrc=s=640x360:d=1','-c:v','libx264','-y','/o/src.mkv'); ff('-f','lavfi','-i','color=c=red:s=300x450','-frames:v','1','-y','/o/p.jpg')
    for i,s in enumerate([['Bleibt','Weg'],['Bleibt'],['Alt'],['Alt'],['Bleibt'],[]]):
        p=movie(i,s); os.link(root+'/src.mkv',p+'.mkv'); os.link(root+'/p.jpg',os.path.dirname(p)+'/poster.jpg')
    d=show(['Bleibt','Serienset']); os.link(root+'/src.mkv',d+'/Season 01/Serie S01E01.mkv'); os.link(root+'/p.jpg',d+'/poster.jpg')
else:
    movie(0,['Bleibt']); movie(1,[]); movie(2,['Neu']); movie(3,['Neu']); movie(4,[],True); show(['Bleibt'])
