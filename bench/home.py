import json,sys,time,urllib.request,urllib.parse,random,statistics,concurrent.futures as cf
base=sys.argv[1]; mode=sys.argv[2]; tok=None
def req(m,p,q=None,b=None):
    u=base+p+('?'+urllib.parse.urlencode(q) if q else '')
    h={'Authorization':'MediaBrowser Client="b", Device="b", DeviceId="b", Version="1"'+(', Token="%s"'%tok if tok else ''),'Content-Type':'application/json'}
    r=urllib.request.Request(u,method=m,headers=h,data=json.dumps(b).encode() if b is not None else (b'' if m=='POST' else None))
    try:
        with urllib.request.urlopen(r,timeout=300) as f: d=f.read()
    except urllib.error.HTTPError as e:
        if mode=='setup' : print(m,p,e.code,e.read()[:300])
        raise
    return json.loads(d) if d[:1] in b'[{' and d else d
def wait():
    for _ in range(150):
        try:
            i=req('GET','/System/Info/Public')
            req('GET','/health'); return i
        except Exception: time.sleep(2)
    raise SystemExit('server not up')
wait()
if mode=='setup':
    for _ in range(30):
        try: req('GET','/Startup/User'); break
        except Exception: time.sleep(2)
    req('POST','/Startup/Configuration',b={'ServerName':'b','UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'})
    req('POST','/Startup/User',b={'Name':'u','Password':'pw'}); req('POST','/Startup/Complete')
a=req('POST','/Users/AuthenticateByName',b={'Username':'u','Pw':'pw'}); tok=a['AccessToken']; uid=a['User']['Id']
def scan():
    t0=time.time(); tid=[t for t in req('GET','/ScheduledTasks') if t['Key']=='RefreshLibrary'][0]['Id']
    st=req('GET','/ScheduledTasks/'+tid)['State']
    if st=='Idle': req('POST','/ScheduledTasks/Running/'+tid); time.sleep(3)
    while True:
        t=req('GET','/ScheduledTasks/'+tid)
        if t['State']=='Idle': break
        time.sleep(10)
        if int(time.time()-t0)%60<10: print(int(time.time()-t0),t.get('CurrentProgressPercentage'),flush=True)
    print('scan',int(time.time()-t0),flush=True)


import subprocess,os
def items(): return req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Video,Movie','SortBy':'SortName'})['Items']
def show(when):
    print('=====',when)
    for x in items():
        d=req('GET','/Items/'+x['Id'],{'userId':uid})
        print(' ',d['Type'],os.path.basename(d['Path']),'| Name',d['Name'],'| Sort',d.get('ForcedSortName'),d.get('SortName'),'| Plot',d.get('Overview'),'| Jahr',d.get('ProductionYear'),'| Tags',d.get('Tags'),'| Genres',d.get('Genres'),'| Leute',[p['Name'] for p in d.get('People',[])],'| Locked',d.get('LockData'))
def nfo(p,t): open('/b/media/'+p,'w').write(t)
av=req('GET','/Libraries/AvailableOptions',{'libraryContentType':'homevideos','isNewLibrary':'true'})
print('Reader',av.get('MetadataReaders'),'Saver',av.get('MetadataSavers'))


os.makedirs('/b/media/Filme',exist_ok=True); os.makedirs('/b/media/Zwei',exist_ok=True)
for lib,n,st in (('Filme','A','Bond Reihe'),('Filme','B','Bond Reihe'),('Zwei','C','Zwei Reihe'),('Zwei','D','Zwei Reihe')):
    d='/b/media/%s/%s'%(lib,n); os.makedirs(d,exist_ok=True); os.link('/b/media/src.mkv',d+'/%s.mkv'%n); open(d+'/%s.nfo'%n,'w').write('<movie><title>%s</title><set><name>%s</name></set></movie>'%(n,st))

A='/b/media/assets/bond reihe'; os.makedirs(A,exist_ok=True)
import shutil
def img(p,src): shutil.copy('/b/media/'+src,p)
os.makedirs('/b/media/Heim/Album',exist_ok=True)
for p in ('Heim/Album/IMG1.jpg','Heim/Album/IMG2.jpg','Heim/flach.jpg','Heim/flach-2.jpg','Heim/lose.jpg','Heim/Urlaub/bild.jpg','Heim/Urlaub/poster.jpg'): img('/b/media/'+p,'rot.jpg')
os.makedirs('/b/media/Heim/Einzel/extras',exist_ok=True); os.link('/b/media/src.mkv','/b/media/Heim/Einzel/extras/Aufbau.mkv')
os.makedirs('/b/media/Heim/Suffix',exist_ok=True); os.link('/b/media/src.mkv','/b/media/Heim/Suffix/film.mkv'); os.link('/b/media/src.mkv','/b/media/Heim/Suffix/film-behindthescenes.mkv')
off=[{'Type':t,'MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]} for t in ('Movie','BoxSet')]
for n in ('Filme','Zwei'): req('POST','/Library/VirtualFolders',{'name':n,'collectionType':'movies','refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media/'+n}],'TypeOptions':off,'EnableRealtimeMonitor':False}})
scan(); time.sleep(5)

img(A+'/poster.jpg','rot.jpg'); img(A+'/background.jpg','rot.jpg')
import hashlib,struct
def box(when):
    print('=====',when)
    for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'BoxSet','SortBy':'SortName'})['Items']:
        r=[]
        for t in ('Primary','Backdrop/0'):
            try: r.append((t,len(req('GET','/Items/%s/Images/%s'%(x['Id'],t)))))
            except Exception as e: r.append((t,str(e)[:20]))
        print('=====  ',x['Name'],'Backdrops',len(x.get('BackdropImageTags') or []),r)
    print('=====   Original noch da',sorted(os.listdir(A)))
box('ohne Dateien'); scan(); time.sleep(4); box('mit rot'); 
img(A+'/background.jpg','blau.jpg'); os.utime(A+'/background.jpg',(time.time()+200,)*2); scan(); time.sleep(4); box('Hintergrund getauscht')
scan(); time.sleep(3); box('nochmal gescannt')
os.remove(A+'/background.jpg'); scan(); time.sleep(4); box('Hintergrund geloescht')
os.remove(A+'/poster.jpg'); scan(); time.sleep(4); box('Poster geloescht')
for v in req('GET','/Library/VirtualFolders'): req('DELETE','/Library/VirtualFolders',{'name':v['Name'],'refreshLibrary':'false'})
for photos in (True,False):
    n='Heim%s'%photos
    req('POST','/Library/VirtualFolders',{'name':n,'collectionType':'homevideos','refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'EnablePhotos':photos,'PathInfos':[{'Path':'/media/Heim'}],'EnableRealtimeMonitor':False}})
    scan(); time.sleep(4); print('===== Fotos aktiv',photos)
    v=[x for x in req('GET','/Users/%s/Views'%uid)['Items'] if x['Name']==n][0]
    def tree(pid,ind):
        for x in req('GET','/Items',{'userId':uid,'ParentId':pid,'Fields':'Path','SortBy':'SortName'})['Items']:
            e=len(req('GET','/Items/%s/SpecialFeatures'%x['Id'],{'userId':uid})) if x['Type']=='Video' else ''
            print('=====  ',ind,x['Type'],os.path.basename(x['Path']),'Extras %s'%e if e!='' else '','Bild' if x.get('ImageTags',{}).get('Primary') else 'kein Bild')
            if x.get('IsFolder'): tree(x['Id'],ind+'   ')
    tree(v['Id'],'')
    req('DELETE','/Library/VirtualFolders',{'name':n,'refreshLibrary':'false'})
