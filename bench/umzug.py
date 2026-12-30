s=open('bench/strict.py').read().split("def items():")[0].replace("'ImageFetchers':[]","'ImageFetchers':['TheMovieDb'],'ImageFetcherOrder':['TheMovieDb']").replace("/media/","/ro/")
exec(s)
O='/b/nfoout/aktiv/ro/'
def items(): return {i['Path'].split('/ro/')[1]:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Series,Season,Episode&Fields=Path&SortBy=SortName')['Items'] if '/ro/' in (i.get('Path') or '')}
def show(w):
    for p,i in sorted(items().items()):
        x=c('GET',f"/Items/{i['Id']}/Images"); print('ST',w,'|',p[:60],'|',[(b['ImageType'],b['Path'].replace('/nfo-out/aktiv/ro/','AUS:').replace('/ro/','ORI:').replace('/config/','INTERN:').split('/')[0][:4]+'../'+b['Path'].split('/')[-1]) for b in x],[c('GET',f"/Items/{i['Id']}/Images/{b['ImageType']}/{b.get('ImageIndex',0)}?maxWidth=50") for b in x[:2]])
def files(w): print('ST DATEIEN',w); [print('ST   ',p) for p in sorted(os.path.relpath(p,O) for p in glob.glob(O+'**/*',recursive=True) if os.path.isfile(p))]
def lib(n): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==n][0]
def full(n,b,w=45): c('POST',f'/Items/{lib(n)}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllMetadata={b}&ReplaceAllImages={b}'); time.sleep(w)
J='/b/ro/Filme/Jaws (1975)/'; subprocess.check_call(['docker','exec','jf','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v','error','-y','-f','lavfi','-i','color=red:s=400x600','-frames:v','1','/m/ro/Filme/Jaws (1975)/folder.jpg']); shutil.copy(J+'folder.jpg',J+'fanart.jpg')
scan(); time.sleep(10); files('ohne Ausgangsordner'); show('ohne Ausgangsordner')
os.makedirs('/b/nfoout/aktiv'); os.system('chmod 777 /b/nfoout/aktiv'); scan(); show('mit Ordner, nur Scan'); full('Filme','false'); full('Serien','false'); files('fehlende gesucht'); show('fehlende gesucht')
