exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
os.makedirs('/b/nfoout/aktiv',exist_ok=True)
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
W={'Kopie weg':'Amateur','ID weg':'Amateur','Andere ID':'Amateur','Fehlende':'Amateur','Richtig, Kopie weg':'Dabei','Unberuehrt':'Amateur'}
def org(k): n=f'{W[k]}. Oil. Latex. (2022)'; return f'/b/ro/ids/{k}/{n}/{n}.nfo'
def cp(k): return org(k).replace('/b/ro','/b/nfoout/aktiv/ro')
ORG='<movie>\n  <title>%s Original</title>\n</movie>\n'
for k in W: p=org(k); os.makedirs(os.path.dirname(p)); shutil.copy('/b/v.mkv',p[:-3]+'mkv'); open(p,'w').write(ORG%k)
c('POST','/Library/VirtualFolders?name=ids&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/ro/ids'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':TF,'ImageFetcherOrder':TF}]}})
def its(): return {i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if '/ro/ids' in i['Path']}
def show(w,ks=W):
    for k in ks:
        x=c('GET',f"/Users/{U}/Items/{I[k]}"); f=cp(k); t=open(f).read() if os.path.exists(f) else None
        print('ID',w,'|',k,'|',x['Name'],'|',list(x['ProviderIds'].values()),'| Text',x.get('Overview'),'| Bilder',list(x.get('ImageTags',{})),'| Studio',[s['Name'] for s in x['Studios']],'| Leute',len(x['People']),'| Kopie',None if t is None else re.findall('<theporndbid>(.*?)<|<uniqueid[^>]*>(.*?)<|<title>(.*?)<',t),flush=True)
scan(); time.sleep(12); I=its(); show('Scan')
def ident(k,s):
    r=c('POST','/Items/RemoteSearch/Movie',{'ItemId':I[k],'SearchInfo':{'Name':s,'Year':2022}}); r=[i for i in r if s in i['Name']]; print('ID Apply',k,r[0]['Name'],c('POST',f'/Items/RemoteSearch/Apply/{I[k]}?replaceAllImages=true',r[0]))
for k in W:
    if k!='Richtig, Kopie weg': ident(k,'Amateur. Oil. Latex. 2')
time.sleep(70); show('falsch zugeordnet')
E0={k:c('GET',f"/Items?userId={U}&Ids={I[k]}&Fields=Etag")['Items'][0].get('Etag') for k in W}
for k in ('Kopie weg','Richtig, Kopie weg','Fehlende'): os.remove(cp(k))
def edit(k,f): t=open(cp(k)).read(); n=f(t); assert n!=t,t; open(cp(k),'w').write(n)
edit('ID weg',lambda t: re.sub(r'\n[^\n]*(theporndb|movies/)[^\n]*','',t,flags=re.I))
edit('Andere ID',lambda t: t.replace('movies/oil-2-Amateur','movies/oil-3-Amateur'))
c('POST',f"/Items/{I['Fehlende']}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false"); time.sleep(10); show('Fehlende Metadaten suchen',['Fehlende'])
scan(); time.sleep(15); show('Scan danach')
print('ID Unberuehrt gleich',E0['Unberuehrt']==c('GET',f"/Items?userId={U}&Ids={I['Unberuehrt']}&Fields=Etag")['Items'][0].get('Etag'))
E1={k:c('GET',f"/Items?userId={U}&Ids={I[k]}&Fields=Etag")['Items'][0].get('Etag') for k in W}
scan(); time.sleep(10); print('ID zweiter Scan aendert',[k for k in W if E1[k]!=c('GET',f"/Items?userId={U}&Ids={I[k]}&Fields=Etag")['Items'][0].get('Etag')])
print('ID Originale gleich',all(open(org(k)).read()==ORG%k for k in W))
