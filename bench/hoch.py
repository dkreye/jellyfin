exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import base64,struct,subprocess,urllib.request
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
import zlib
def png(w,h):
    raw=b''.join(b'\0'+bytes([90,40,120])*w for _ in range(h)); k=lambda t,d: struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    return b'\x89PNG\r\n\x1a\n'+k(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+k(b'IDAT',zlib.compress(raw))+k(b'IEND',b'')
os.makedirs('/b/nfoout/aktiv',exist_ok=True); O='/b/nfoout/aktiv/ro/hk/'
N={'alt-nurCover':'Dabei','alt-hatQuer':'Anal','neu-nurCover':'Dabei','neu-hatQuer':'Anal'}
for k,w in N.items(): d=f'/b/ro/hk/{k}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{k}.mkv'); open(f'{d}/{k}.nfo','w').write(f'<movie>\n  <title>{k}</title>\n  <theporndbid>movies/oil-1-{w}</theporndbid>\n</movie>\n')
def opt(save,img): return {'Enabled':True,'PathInfos':[{'Path':'/ro/hk'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':save,'MetadataSavers':['Nfo'] if save else [],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':img,'ImageFetcherOrder':img}]}
c('POST','/Library/VirtualFolders?name=hk&collectionType=movies&refreshLibrary=false',{'LibraryOptions':opt(False,[])}); scan()
I={i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']}
def dim(p): b=open(p,'rb').read(24); return '%dx%d'%struct.unpack('>II',b[16:24])
def show(w):
    for k in N:
        im=[(b['ImageType'],b['Path'].split('/')[1]+'../'+os.path.basename(b['Path']),f"{b.get('Width')}x{b.get('Height')}") for b in c('GET',f'/Items/{I[k]}/Images')]
        print('HK',w,'|',k,'|',im,'| AUSGANG',[(os.path.basename(p),dim(p)) for p in sorted(glob.glob(O+k+'/*')) if p.endswith(('png','jpg'))],flush=True)
for k in ('alt-nurCover','alt-hatQuer'):
    r=urllib.request.Request(sys.argv[1]+f'/Items/{I[k]}/Images/Backdrop',data=base64.b64encode(png(400,600)),method='POST',headers={'Content-Type':'image/png','Authorization':f'MediaBrowser Client="t", Device="t", DeviceId="t", Version="1", Token="{T}"'})
    print('HK Upload',k,urllib.request.urlopen(r).status)
show('intern altes Cover')
L=[v['ItemId'] for v in c('GET','/Library/VirtualFolders') if v['Name']=='hk'][0]; print('HK Optionen',c('POST','/Library/VirtualFolders/LibraryOptions',{'Id':L,'LibraryOptions':opt(True,['ThePornDB'])}))
def ref(a): c('POST',f'/Items/{L}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllMetadata={a}&ReplaceAllImages=false'); time.sleep(25)
ref('true'); show('alle ersetzen ohne Bilder')
for m in ('dry-run','delete'): print('HK SKRIPT '+subprocess.run(['bash','bench/hochkant_fanart.sh',m,'/b/nfoout/aktiv','/b/conf/metadata/library'],capture_output=True,text=True).stdout.replace('\n','\nHK SKRIPT '))
ref('false'); show('geloescht, fehlende'); ref('true'); show('nochmal alle ersetzen'); print('HK fertig')
