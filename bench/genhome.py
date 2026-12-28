import os,subprocess,sys
root=sys.argv[1]
os.makedirs(root,exist_ok=True)
subprocess.check_call(['docker','run','--rm','--entrypoint','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v',root+':/o','jellyfin/jellyfin:12.4','-v','error','-f','lavfi','-i','testsrc=s=640x360:d=1','-c:v','libx264','-y','/o/src.mkv'])
for n,i in (('303 (2018)','501170'),('303 - Fassung (2018)','603')):
    d=root+'/Filme/'+n; os.makedirs(d); os.link(root+'/src.mkv',d+'/'+n+'.mkv')
    open(d+'/movie.nfo','w').write('<movie>\n  <title>'+n+'</title>\n  <uniqueid type="tmdb">'+i+'</uniqueid>\n  <set>\n    <name>303</name>\n  </set>\n</movie>\n')
os.system('chmod -R a+rwX '+root)
