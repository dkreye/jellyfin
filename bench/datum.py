exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import subprocess
def nfo(t,extra): return f'<movie>\n  <title>{t}</title>\n{extra}  <set>\n    <name>Erik</name>\n  </set>\n</movie>\n'
D={1:'  <year>2026</year>\n  <premiered>2026-05-01</premiered>\n',2:'  <year>2026</year>\n  <premiered>2026-06-01</premiered>\n',3:'  <year>2026</year>\n  <premiered>2026-07-01</premiered>\n'}
def f(i): return f'/b/da/Erik {i} (1989)/Erik {i} (1989).nfo'
def lege(p,t,e): os.makedirs(os.path.dirname(p),exist_ok=True); shutil.copy('/b/v.mkv',p[:-3]+'mkv'); open(p,'w').write(nfo(t,e))
for i,e in D.items(): lege(f(i),f'Erik {i}',e)
# Datei mit Erzeugungsdatum, NFO nur mit Jahr
p='/b/da/Nur Jahr (1990)/Nur Jahr (1990).nfo'; os.makedirs(os.path.dirname(p)); open(p,'w').write('<movie>\n  <title>Nur Jahr</title>\n  <year>1990</year>\n</movie>\n'); shutil.copy('/b/datum.mkv',p[:-3]+'mkv')
x=c('GET','/System/Configuration'); x['EnableGroupingMoviesIntoCollections']=True; print('DA Konfiguration',c('POST','/System/Configuration',x))
c('POST','/Library/VirtualFolders?name=da&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/da'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def show(w):
    L=c('GET','/Library/VirtualFolders'); lid=[i['ItemId'] for i in L if i['Name']=='da'][0]
    q=lambda e: [(i['Type'],i['Name'],i.get('PremiereDate','')[:10],i.get('ProductionYear')) for i in c('GET',f'/Items?userId={U}&ParentId={lid}&Recursive=true&Fields=PremiereDate&SortBy=PremiereDate,SortName&SortOrder=Descending,Ascending'+e)['Items']]
    print('DA',w,'| Reihe |',q('&IncludeItemTypes=Movie,Video,MusicVideo&CollapseBoxSetItems=false'),flush=True); print('DA',w,'| Durchsuchen |',q('&IncludeItemTypes=Movie'),flush=True)
    for z in glob.glob('/b/conf/data/collections/*/collection.xml'): print('DA',w,'| XML |',re.findall('<(?:PremiereDate|ProductionYear)>[^<]*',open(z).read()),flush=True)
def box(): return c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=BoxSet')['Items'][0]['Id']
def ref(i,a): c('POST',f'/Items/{i}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata={a}&Recursive=true'); time.sleep(8)
scan(); time.sleep(12); scan(); time.sleep(8); show('zuerst 2026')
for i in D: t=open(f(i)).read(); open(f(i),'w').write(t.replace('2026','1989'))
scan(); time.sleep(10); show('NFO auf 1989, Scan'); scan(); time.sleep(8); show('zweiter Scan')
ref(box(),False); show('Sammlung fehlende'); ref(box(),True); show('Sammlung alle ersetzen')
[ref(i['Id'],True) for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&CollapseBoxSetItems=false')['Items'] if i['Name']=='Nur Jahr']; show('Film alle ersetzen')
print('DA fertig')
