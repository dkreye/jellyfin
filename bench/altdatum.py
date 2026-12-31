exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import sqlite3,subprocess
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
n='Dabei. Oil. Latex. (2022)'; os.makedirs('/b/nfoout/aktiv',exist_ok=True)
W=('fehlende','alle','scan')
f=lambda k: f'/b/ro/ad/{k}/{n}/{n}.nfo'
out=lambda k: f(k).replace('/b/ro','/b/nfoout/aktiv/ro')
for k in W: os.makedirs(os.path.dirname(f(k))); shutil.copy('/b/datum.mkv',f(k)[:-3]+'mkv'); open(f(k),'w').write('<movie>\n  <title>Mein Titel</title>\n  <year>2022</year>\n  <theporndbid>movies/oil-1-Dabei</theporndbid>\n</movie>\n')
def lib(on):
    c('DELETE','/Library/VirtualFolders?name=ad&refreshLibrary=false') if on is None else c('POST','/Library/VirtualFolders?name=ad&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/ro/ad'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def show(w):
    for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'],key=lambda i:i['Path']):
        k=i['Path'].split('/')[3]; print('AD',w,'|',k,'|',i.get('PremiereDate','')[:19],i.get('ProductionYear'),'| NFO',re.findall('<(?:premiered|releasedate|year)>[^<]*',open(out(k)).read()) if os.path.exists(out(k)) else 'keine Kopie',flush=True)
lib(True); scan(); time.sleep(15); show('Scan')
# Wie vor dem 31.12.: Datum der Videodatei ist gespeichert, die Kopie hat noch keines
subprocess.run(['docker','stop','jf'],capture_output=True); db=sqlite3.connect(glob.glob('/b/conf/data/jellyfin.db')[0]); print('AD DB',db.execute("update BaseItems set PremiereDate='2026-08-01 10:00:00' where Path like '/ro/ad/%.mkv'").rowcount); db.commit(); db.close()
for k in W:
    t=open(out(k)).read(); open(out(k),'w').write(re.sub(r'  <(premiered|releasedate)>[^\n]*\n','',t))
subprocess.run(['docker','start','jf'],capture_output=True); time.sleep(25); show('altes Datum gespeichert')
I={i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']}
def ref(k,a): c('POST',f'/Items/{I[k]}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata={a}'); time.sleep(8)
ref('fehlende',False); ref('alle',True); scan(); time.sleep(10); show('aktualisiert')
ref('fehlende',True); show('fehlende, danach alle ersetzen')
# Schon verfaelschte Kopie aufraeumen
t=open(out('fehlende')).read(); t=re.sub(r'<premiered>[^<]*','<premiered>2026-08-01',re.sub(r'<releasedate>[^<]*','<releasedate>2026-08-01',t)); open(out('fehlende'),'w').write(t); scan(); time.sleep(8); show('Kopie verfaelscht')
print(subprocess.run(['bash','bench/nfo_falsches_datum.sh','delete-date','/b/nfoout/aktiv'],capture_output=True,text=True).stdout.replace('\n','\nAD SKRIPT ')); scan(); time.sleep(8); show('Skript, Scan'); ref('fehlende',False); show('Skript, fehlende'); print('AD fertig')
