exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import sqlite3,subprocess
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
n='Dabei. Oil. Latex. (2022)'; E=('International','US',"Director's Son's Cut")
for e in E:
    d=f'/b/ro/erik/{n} {{edition-{e}}}'; b=d+f'/{n} {{edition-{e}}}'+(' - en (552p)' if e[0]=='D' else ''); os.makedirs(d); shutil.copy('/b/datum.mkv' if e[0]=='D' else '/b/v.mkv',b+'.mkv'); open(b+'.nfo','w').write('<movie>\n  <title>Mein Titel</title>\n  <year>2022</year>\n  <theporndbid>movies/oil-1-Dabei</theporndbid>\n</movie>\n')
os.makedirs('/b/ro/ohne/Nur Datei (2020)'); shutil.copy('/b/datum.mkv','/b/ro/ohne/Nur Datei (2020)/Nur Datei (2020).mkv')
os.makedirs('/b/ro/ohne/Nur Ordner (2019)'); shutil.copy('/b/datum.mkv','/b/ro/ohne/Nur Ordner (2019)/Nur Ordner.mkv')
os.makedirs('/b/ro/serie/Serie (2020)/Season 01'); shutil.copy('/b/datum.mkv','/b/ro/serie/Serie (2020)/Season 01/Serie S01E03.mkv')
os.makedirs('/b/ro/heim/Urlaub'); shutil.copy('/b/datum.mkv','/b/ro/heim/Urlaub/Strand.mkv')
shutil.copy('/b/datum.mkv','/b/ro/heim/Urlaub/Wald.mkv'); open('/b/ro/heim/Urlaub/Wald.nfo','w').write('<movie>\n  <title>NFO-Titel</title>\n  <plot>NFO-Text</plot>\n  <year>1999</year>\n  <premiered>1999-07-08</premiered>\n  <genre>NFO-Genre</genre>\n</movie>\n')
os.makedirs('/b/ro/musik/Lied (2001)'); shutil.copy('/b/datum.mkv','/b/ro/musik/Lied (2001)/Lied.mkv'); open('/b/ro/musik/Lied (2001)/Lied.nfo','w').write('<musicvideo>\n  <title>NFO-Lied</title>\n  <artist>NFO-Band</artist>\n  <year>1998</year>\n  <premiered>1998-02-03</premiered>\n</musicvideo>\n')
for z in ('datum','v'):
    for l in ('heim','musik'): os.makedirs(f'/b/ro/{l}/{z}'); shutil.copy(f'/b/{z}.mkv',f'/b/ro/{l}/{z}/Test (2006).mkv')
for f in ('Iso (2006-07-15)','Deutsch (15.07.2006)','Nur NFO-Jahr (2006-07-15)'):
    for l in ('heim','musik'): shutil.copy('/b/datum.mkv',f'/b/ro/{l}/{f}.mkv')
open('/b/ro/heim/Nur NFO-Jahr (2006-07-15).nfo','w').write('<movie>\n  <title>Mit NFO</title>\n  <premiered>1999-07-08</premiered>\n</movie>\n')
def lib(name,typ,paths,T): c('POST',f'/Library/VirtualFolders?name={name}&collectionType={typ}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':p} for p in paths],'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'TypeOptions':[{'Type':t,'MetadataFetchers':T,'MetadataFetcherOrder':T,'ImageFetchers':[],'ImageFetcherOrder':[]} for t in ('Movie','Series','Season','Episode')]}})
lib('filme','movies',['/ro/erik'],TF); lib('ohne','movies',['/ro/ohne'],[]); lib('serien','tvshows',['/ro/serie'],[]); lib('heim','homevideos',['/ro/heim'],[]); lib('musik','musicvideos',['/ro/musik'],[])
def show(w):
    for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Episode,Video,MusicVideo&Fields=Path,Overview,Genres,Studios')['Items'],key=lambda i:i['Path']):
        print('ER',w,'|',i['Type'],i['Path'][4:][-60:],'|',i['Name'],i.get('Artists'),i.get('PremiereDate','-')[:10],i.get('ProductionYear'),i.get('IndexNumber'),i.get('Overview'),i.get('Genres'),[s['Name'] for s in i.get('Studios',[])],flush=True)
scan(); time.sleep(15); show('Scan')
def alt():
    subprocess.run(['docker','stop','jf'],capture_output=True); db=sqlite3.connect(glob.glob('/b/conf/data/jellyfin.db')[0]); print('ER DB',db.execute("update BaseItems set PremiereDate='2026-06-15 10:00:00' where Path like '/ro/erik/%Son%.mkv'").rowcount); db.commit(); db.close(); subprocess.run(['docker','start','jf'],capture_output=True); time.sleep(25)
def ref(a):
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Video,MusicVideo')['Items']: c('POST',f"/Items/{i['Id']}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata={a}")
    time.sleep(12)
alt(); show('alt'); ref(False); show('fehlende'); alt(); ref(True); show('alle ersetzen'); print('ER fertig')
