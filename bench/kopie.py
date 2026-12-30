exec(open('bench/dup.py').read().split("import json\n")[0])
import json; os.makedirs('/b/nfoout/aktiv',exist_ok=True)
A='<movie>\n  <title>Alt</title>\n  <plot>Original</plot>\n</movie>\n'
V={'Scan':('Default','false'),'Fehlende':('FullRefresh','false'),'Ersetzen':('FullRefresh','true')}
def rel(n): return f'ro/kop/{n} (2001)/{n} (2001).nfo'
N=[a+v for a in ('Edit','Sofort','Weg') for v in V]+['WegSperre']
for n in N:
    p='/b/'+rel(n); os.makedirs(os.path.dirname(p)); shutil.copy('/b/v.mkv',p[:-3]+'mkv'); open(p,'w').write(A)
c('POST','/Library/VirtualFolders?name=kop&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/ro/kop'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[]}]}})
def items(): return {i['Path'].split('/')[-2][:-7]:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if '/ro/kop' in i['Path']}
scan(); time.sleep(5); I={k:v['Id'] for k,v in items().items()}
def show(w,n): x=c('GET',f"/Users/{U}/Items/{I[n]}"); print('KO',w,n,'|',x['Name'],'|',x.get('Overview'),'|','gesperrt' if x.get('IsUnmatched') else 'frei')
for n in N[:-1]: x=c('GET',f'/Users/{U}/Items/{I[n]}'); x.update(Name='In Jellyfin'); c('POST',f'/Items/{I[n]}',x)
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
scan(); time.sleep(5)
for n in N: show('nach Scan aller',n)
