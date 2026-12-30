exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
n='Dabei. Oil. Latex. (2022)'; os.makedirs('/b/nfoout/aktiv',exist_ok=True)
ID='  <theporndbid>movies/oil-1-Dabei</theporndbid>\n'; K0='<movie>\n  <title>Mein Titel</title>\n  <!-- Notiz -->\n'
W={'kurz':K0+ID+'  <userrating>9</userrating>\n</movie>\n','liste':K0+'  <studio>Eigenes</studio>\n  <tag>eigen</tag>\n  <actor>\n    <name>Wer</name>\n  </actor>\n  <set>\n    <name>Meine</name>\n  </set>\n'+ID+'</movie>\n','gesperrt':K0+'  <lockdata>true</lockdata>\n'+ID+'</movie>\n','nomatch':K0+'  <nomatch>true</nomatch>\n</movie>\n','fest':K0+ID+'</movie>\n'}
def f(k): return f"/b/{'ro/' if k=='fest' else ''}nach/{k}/{n}/{n}.nfo"
def out(k): return f(k) if k!='fest' else f(k).replace('/b/ro','/b/nfoout/aktiv/ro')
for k,t in W.items(): os.makedirs(os.path.dirname(f(k))); shutil.copy('/b/v.mkv',f(k)[:-3]+'mkv'); open(f(k),'w').write(t)
c('POST','/Library/VirtualFolders?name=nach&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/nach'},{'Path':'/ro/nach'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
def show(w,ks=W):
    for k in ks: print('NACH',w,'|',k,'|',re.sub(r'\s*\n\s*',' ',open(out(k)).read()) if os.path.exists(out(k)) else None,flush=True)
scan(); time.sleep(15); show('Scan')
I={i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']}
t={k:open(out(k)).read() for k in W if os.path.exists(out(k))}
def ref(k,a): return c('POST',f'/Items/{I[k]}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata={a}')
scan(); [ref(k,False) for k in W]; time.sleep(20); print('NACH unveraendert nach Scan und fehlende',all(open(out(k)).read()==v for k,v in t.items()))
g=re.sub(r'  <actor>.*</actor>\n|  <director>[^\n]*\n|  <tagline>[^\n]*\n','',t['kurz'],flags=re.S); assert g!=t['kurz']; open(out('kurz'),'w').write(g); scan(); time.sleep(8); show('ohne Personen, nur Scan',['kurz']); ref('kurz',False); time.sleep(12); show('danach fehlende',['kurz'])
ref('liste',True); time.sleep(12); show('alle ersetzen',['liste']); print('NACH Original gleich',open(f('fest')).read()==W['fest'])
