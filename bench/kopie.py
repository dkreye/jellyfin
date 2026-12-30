exec(open('bench/dup.py').read().split("import json\n")[0])
import json; os.makedirs('/b/nfoout/aktiv',exist_ok=True)
A='<movie>\n  <title>Alt</title>\n  <plot>Original</plot>\n</movie>\n'
V={'Scan':('Default','false'),'Fehlende':('FullRefresh','false'),'Ersetzen':('FullRefresh','true')}
def rel(n): return f'ro/kop/{n} (2001)/{n} (2001).nfo'
N=[a+v for a in ('Edit','Sofort','Weg') for v in V]+['WegSperre','Alte Zeit','Fehlende dann Scan','Ohne NFO']
for n in N:
    p='/b/'+rel(n); os.makedirs(os.path.dirname(p)); shutil.copy('/b/v.mkv',p[:-3]+'mkv'); open(p,'w').write(A)
os.remove('/b/'+rel('Ohne NFO'))
s='/b/ro/ser/Serie/Season 01'; os.makedirs(s); shutil.copy('/b/v.mkv',s+'/Serie S01E01.mkv'); open('/b/ro/ser/Serie/tvshow.nfo','w').write('<tvshow>\n  <title>Serie</title>\n  <namedseason number="1">Erste</namedseason>\n</tvshow>\n'); open(s+'/season.nfo','w').write('<season>\n  <title>Staffel</title>\n</season>\n'); open(s+'/Serie S01E01.nfo','w').write('<episodedetails>\n  <title>Folge</title>\n</episodedetails>\n')
os.makedirs('/b/neu/Frei (2003)'); shutil.copy('/b/v.mkv','/b/neu/Frei (2003)/Frei (2003).mkv'); os.system('chmod -R 777 /b/neu')
c('POST','/Library/VirtualFolders?name=kop&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/ro/kop'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[]}]}})
for n,ty,pa in (('ser','tvshows','/ro/ser'),('neu','movies','/m/neu')): c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':pa}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':x,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[]} for x in ('Movie','Series','Season','Episode')]}})
def tags(): return {i['Path']:i.get('Etag') for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Series,Season,Episode&Fields=Path,Etag')['Items']}
def still(w):
    a=tags(); scan(); time.sleep(5); b=tags(); print('KO RUHE',w,len(b),'Titel, gespeichert:',[k.split('/')[-1] for k in b if a.get(k)!=b[k]])
def items(): return {i['Path'].split('/')[-2][:-7]:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if '/ro/kop' in i['Path']}
scan(); time.sleep(5); I={k:v['Id'] for k,v in items().items()}
still('zweiter Scan'); still('dritter Scan')
def show(w,n): x=c('GET',f"/Users/{U}/Items/{I[n]}"); print('KO',w,n,'|',x['Name'],'|',x.get('Overview'),'|','gesperrt' if x.get('IsUnmatched') else 'frei')
for n in N[:-4]+['Alte Zeit','Fehlende dann Scan']: x=c('GET',f'/Users/{U}/Items/{I[n]}'); x.update(Name='In Jellyfin'); c('POST',f'/Items/{I[n]}',x)
c('POST',f"/Items/{I['WegSperre']}/Unmatch")
def cp(n): return '/b/nfoout/aktiv/'+rel(n)
for n in N: print('KO Kopie da',n,os.path.exists(cp(n)))
def ref(n,v): m,a=V[v]; c('POST',f'/Items/{I[n]}/Refresh?Recursive=true&ImageRefreshMode=Default&MetadataRefreshMode={m}&ReplaceAllMetadata={a}'); time.sleep(6)
def edit(n): p=cp(n); x=open(p).read(); open(p,'w').write(x.replace('In Jellyfin','In Kopie').replace('Original','Text Kopie'))
for v in V: edit('Sofort'+v); ref('Sofort'+v,v); show('sofort bearbeitet',f'Sofort{v}')
time.sleep(75)
for v in V: edit('Edit'+v); ref('Edit'+v,v); show('nach 75 s bearbeitet','Edit'+v)
for v in V: os.remove(cp('Weg'+v)); ref('Weg'+v,v); show('Kopie geloescht','Weg'+v)
os.remove(cp('WegSperre')); ref('WegSperre','Scan'); show('Kopie geloescht, Scan','WegSperre'); ref('WegSperre','Ersetzen'); show('Kopie geloescht, Ersetzen','WegSperre')
def put(p,x,t): open(p,'w').write(x); os.utime(p,(t,t))
put(cp('Alte Zeit'),A.replace('Alt','Von 2020'),1577836800)
edit('Fehlende dann Scan'); ref('Fehlende dann Scan','Fehlende'); show('nach Fehlende','Fehlende dann Scan')
put('/b/'+rel('Ohne NFO'),A.replace('Alt','NFO von 2020'),1577836800)
scan(); time.sleep(5)
for n in N: show('nach Scan aller',n)
still('danach'); still('noch einmal')
f=[i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if 'Frei' in i['Path']][0]['Id']
x=c('GET',f'/Users/{U}/Items/{f}'); x.update(Name='Frei bearbeitet'); c('POST',f'/Items/{f}',x); still('nach Bearbeiten in Jellyfin')
