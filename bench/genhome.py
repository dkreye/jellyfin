import os,subprocess,sys,json
root=sys.argv[1]; step=int(sys.argv[2])
def ff(*a): subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error',*a])

os.makedirs(root,exist_ok=True)
ff('-f','lavfi','-i','testsrc=s=640x360:d=1','-c:v','libx264','-metadata','title=Eingebettet','-y','/o/src.mkv')
for p in ('Heim/flach','Heim/ohne','Heim/Urlaub/ordner','Heim/Urlaub/zwei','Heim/Einzel/datei'):
    os.makedirs(os.path.dirname(root+'/'+p),exist_ok=True); os.link(root+'/src.mkv',root+'/'+p+'.mkv')
ff('-f','lavfi','-i','color=red:s=640x360:d=1','-frames:v','1','-y','/o/rot.jpg')
ff('-f','lavfi','-i','testsrc=s=1280x720:d=1','-frames:v','1','-y','/o/blau.jpg')
os.system('chmod -R a+rwX '+root)
