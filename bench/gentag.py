import os,subprocess,sys
root=sys.argv[1]; second=len(sys.argv)>2
def ff(*a): subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error',*a])
def nfo(i,extra):
    n='Film %d (200%d)'%(i,i); d='%s/Filme/%s'%(root,n); os.makedirs(d,exist_ok=True)
    open(d+'/'+n+'.nfo','w').write('<movie><title>Film %d</title><year>200%d</year><uniqueid type="imdb">tt000000%d</uniqueid>%s</movie>'%(i,i,i,extra)); return d+'/'+n
T=lambda *t:''.join('<tag>%s</tag>'%x for x in t)
if second:
    nfo(4,T('topic-Neu','andere')); nfo(5,T('topic-Neu')); sys.exit()
os.makedirs(root+'/Filme',exist_ok=True)
ff('-f','lavfi','-i','testsrc=s=640x360:d=1','-c:v','libx264','-y','/o/src.mkv')
for i,c in enumerate(['red','green','blue','yellow','white','gray']):
    ff('-f','lavfi','-i','color=c=%s:s=300x450'%c,'-frames:v','1','-y','/o/%d.jpg'%i)
    e=[T('fav-Zoe','topic-Hunde')+'<set>Reihe</set>',T('fav-Zoe','topic-Hunde')+'<set>Reihe</set>',T('fav-Zoe'),T('topic-Einzeln'),'',''][i]
    p=nfo(i,e); os.link(root+'/src.mkv',p+'.mkv'); os.link(root+'/%d.jpg'%i,os.path.dirname(p)+'/poster.jpg')
