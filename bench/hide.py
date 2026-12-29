exec(open('bench/dup.py').read().split("import json\n")[0])
def film(n):
    os.makedirs(f'/b/ro/Filme/{n}'); shutil.copy('/b/v.mkv',f'/b/ro/Filme/{n}/{n}.mkv')
film('Film A (2001)'); film('Film B (2002)'); shutil.copy('/b/v.mkv','/b/ro/Filme/Film B (2002)/Film B (2002) - 4K.mkv')
for s in ('Serie A','Serie B'):
    d=f'/b/ro/Serien/{s}/Season 01'; os.makedirs(d)
    for e in (1,2,3): shutil.copy('/b/v.mkv',f'{d}/{s} S01E0{e}.mkv')
for n,ty in (('Filme','movies'),('Serien','tvshows')): print('ST LIB',c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/ro/'+n}],'EnableRealtimeMonitor':False,'TypeOptions':[]}}))
scan()
A={}
for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Episode&Fields=Path')['Items']: A[i['Path'].split('/')[-1][:-4]]=i['Id']
print('ST',sorted(A))
def name(i): return (i.get('SeriesName') or '')+' '+i['Name']
def show(w):
    r=c('GET',f'/UserItems/Resume?userId={U}&MediaTypes=Video')['Items']; n=c('GET',f'/Shows/NextUp?userId={U}&EnableResumable=false')['Items']; f=c('GET',f'/Items?userId={U}&Recursive=true&Filters=IsResumable&IncludeItemTypes=Movie,Episode')['Items']
    print('ST',w,'| Weiter:',[(name(i),i['UserData']['PlaybackPositionTicks']) for i in r],'| Naechste:',[name(i) for i in n],'| Filter:',len(f))
def hide(i,h='?Hide=true'): return c('POST',f'/Users/{U}/Items/{i}/HideFromResume{h}')
def start(i): c('POST',f'/UserItems/{i}/UserData?userId={U}',{'PlaybackPositionTicks':50000000,'LastPlayedDate':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime())})
def seen(i): c('POST',f'/UserPlayedItems/{i}?userId={U}&datePlayed='+time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()))
start(A['Film A (2001)']); k=[x for x in A if x.startswith('Film B')][0]; v=c('GET',f'/Users/{U}/Items/{A[k]}')['MediaSources']; print('ST Versionen',len(v)); start(v[1]['Id'])
seen(A['Serie A S01E01']); start(A['Serie A S01E02']); seen(A['Serie B S01E01']); time.sleep(2); show('Start')
hide(A['Film A (2001)']); show('Film A weg'); hide(v[1]['Id']); show('Film B (zweite Version) weg'); hide(A['Serie A S01E02']); show('Serie A weg'); hide(A['Serie B S01E02']); show('Serie B weg')
print('ST Detailseite Serie B',[name(i) for i in c('GET',f"/Shows/NextUp?userId={U}&seriesId="+c('GET',f"/Users/{U}/Items/{A['Serie B S01E02']}")['SeriesId'])['Items']])
hide(A['Film A (2001)'],'?Hide=false'); show('Film A zurueckgeholt'); hide(A['Film A (2001)'],''); time.sleep(1)
c('POST','/Sessions/Playing',{'ItemId':A['Film A (2001)'],'MediaSourceId':A['Film A (2001)'],'PlaySessionId':'x','CanSeek':True,'PlayMethod':'DirectPlay'}); time.sleep(2); show('Film A abgespielt')
seen(A['Serie B S01E02']); show('Serie B naechste Folge gesehen')
start(A['Serie A S01E02']); show('Serie A fortgesetzt')
for bad in ('00000000000000000000000000000001',):
    try: print('ST unbekannt',hide(bad))
    except Exception as e: print('ST unbekannt',e)
