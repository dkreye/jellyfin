exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
n='Dabei. Oil. Latex. (2022)'; W=('neu','aufheben','hand','gesperrt')
f=lambda k: f'/b/sp/{k}/{n}/{n}.nfo'
for k in W:
    os.makedirs(os.path.dirname(f(k))); shutil.copy('/b/v.mkv',f(k)[:-3]+'mkv')
    if k=='hand': open(f(k),'w').write('<movie>\n  <title>Hand</title>\n  <lockdata>true</lockdata>\n</movie>\n')
    if k=='gesperrt': open(f(k),'w').write('<movie>\n  <title>Fertig</title>\n  <lockdata>true</lockdata>\n  <theporndbid>movies/oil-1-Dabei</theporndbid>\n</movie>\n')
s='/b/se/Meine Serie (2001)'; os.makedirs(s+'/Season 01'); open(s+'/tvshow.nfo','w').write('<tvshow>\n  <title>Meine Serie</title>\n  <tmdbid>77</tmdbid>\n</tvshow>\n')
for e in (1,2): p=f'{s}/Season 01/Meine Serie S01E0{e}'; shutil.copy('/b/v.mkv',p+'.mkv'); open(p+'.nfo','w').write(f'<episodedetails>\n  <title>Folge {e}</title>\n  <season>1</season>\n  <episode>{e}</episode>\n  <tmdbid>77{e}</tmdbid>\n</episodedetails>\n')
O={'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo']}
c('POST','/Library/VirtualFolders?name=sp&collectionType=movies&refreshLibrary=false',{'LibraryOptions':dict(O,PathInfos=[{'Path':'/m/sp'}],TypeOptions=[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}])})
c('POST','/Library/VirtualFolders?name=se&collectionType=tvshows&refreshLibrary=false',{'LibraryOptions':dict(O,PathInfos=[{'Path':'/m/se'}],TypeOptions=[{'Type':t,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]} for t in ('Series','Season','Episode')])})
def show(w,ks=W):
    print('SP UHR',time.strftime('%H:%M:%S'),w,flush=True)
    for k in ks:
        x=c('GET',f"/Users/{U}/Items/{I[k]}"); t=open(f(k)).read() if os.path.exists(f(k)) else ''
        print('SP',w,'|',k,'|',x['Name'],x['ProviderIds'],'Sperre',x.get('LockData'),'unmatched',x.get('IsUnmatched'),'Leute',len(x['People']),'| NFO',re.findall('<(?:lockdata|nomatch|theporndbid|title|plot)>[^<]*',t),flush=True)
def serie(w): print('SP',w,'| Serie |',{os.path.basename(p):re.findall('<(?:lockdata|tmdbid|title)>[^<]*',open(p).read()) for p in sorted(glob.glob(glob.escape(s)+'/**/*.nfo',recursive=True))},[(i['Name'],i.get('ProviderIds'),i.get('LockData')) for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Series,Season,Episode&Fields=ProviderIds,Settings')['Items']],flush=True)
scan(); time.sleep(15); I={i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']}; S=c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Series')['Items'][0]['Id']; show('Scan'); serie('Scan')
print('SP Aufheben',[c('POST',f'/Items/{i}/Unmatch') for i in (I['aufheben'],S)],'gesperrt mit ID:',c('POST',f"/Items/{I['gesperrt']}/Unmatch"))
R={'Name':'Dabei','ProviderIds':{'ThePornDB':'movies/oil-1-Dabei'},'SearchProviderName':'ThePornDB Movies'}
print('SP Identifizieren gesperrt mit ID:',c('POST',f"/Items/RemoteSearch/Apply/{I['gesperrt']}?replaceAllImages=true",R)); time.sleep(5); show('aufgehoben',['aufheben']); serie('aufgehoben')
scan(); [c('POST',f'/Items/{I[k]}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata={a}') for k in ('aufheben','hand') for a in (False,True)]; time.sleep(20); show('nach Scan, fehlende, alle',['aufheben','hand','gesperrt'])
print('SP Identifizieren',c('POST',f"/Items/RemoteSearch/Apply/{I['aufheben']}?replaceAllImages=true",R),c('POST',f"/Items/RemoteSearch/Apply/{S}?replaceAllImages=false",{'Name':'Meine Serie','ProviderIds':{'Tmdb':'88'}})); time.sleep(8); show('identifiziert',['aufheben']); serie('identifiziert')
t=open(f('hand')).read(); open(f('hand'),'w').write(t.replace('<lockdata>true','<lockdata>false')); scan(); time.sleep(12); show('Sperre in NFO weg',['hand'])
