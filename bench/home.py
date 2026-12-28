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



import os,difflib
M='/b/media/'
def rd(p): return open(M+p).read()
def items(t='Movie'): return req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':t,'Fields':'Path'})['Items']
def find(part,t='Movie'): return [x for x in items(t) if part in x['Path']][0]['Id']
def info(when,i):
    d=req('GET','/Items/'+i,{'userId':uid}); im=[(x['ImageType'],os.path.basename(x['Path'])) for x in req('GET','/Items/%s/Images'%i)]
    print('  ',when,'|',d['Name'],d.get('ProductionYear'),d.get('ProviderIds'),'unmatched',d.get('IsUnmatched'),'| Plot',(d.get('Overview') or '')[:40],'| Genres',d.get('Genres'),'| Tags',(d.get('Tags') or [])[:4],'| Leute',len(d.get('People') or []),'| Edition',d.get('Edition'),'| gesehen',d['UserData']['Played'],d['UserData'].get('Rating'),'|',im)
def un(i,**q):
    t=time.time()
    try: req('POST','/Items/%s/Unmatch'%i,q); print('   Zuordnung aufgehoben in %.1fs'%(time.time()-t))
    except Exception as e: print('FEHLER',e)
def ref(i): req('POST','/Items/%s/Refresh'%i,{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'FullRefresh','ReplaceAllMetadata':'true','ReplaceAllImages':'true'}); time.sleep(12)
def lib(n,ct,path): req('POST','/Library/VirtualFolders',{'name':n,'collectionType':ct,'refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':path}],'EnableRealtimeMonitor':True,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'AutomaticallyAddToCollection':True}})
def ls(d): return sorted(os.listdir(M+d))
if mode=='setup':
    lib('Filme','movies','/media/Filme'); lib('Serien','tvshows','/media/Serien')
    scan(); time.sleep(15); print('Sammlung',[(b['Name'],b['Id'][:5]) for b in items('BoxSet')]); info('303 original',items('BoxSet')[0]['Id'])
else:
    def neu(p): os.makedirs(os.path.dirname(M+p),exist_ok=True); os.link(M+'src.mkv',M+p)
    neu('Filme/Der Pate (1972)/Der Pate (1972).mkv'); neu('Filme/La strada (1954)/La strada (1954).mkv'); neu('Filme/Die Verachtung (1963)/Die Verachtung (1963).mkv'); neu('Filme/La La Land (2016)/La La Land (2016).mkv'); os.system('chmod -R a+rwX /b/media'); scan(); time.sleep(12)
    b=[x['Id'] for x in items('BoxSet') if x['Name']=='303'][0]
    i=find('Der Pate'); d=req('GET','/Items/'+i,{'userId':uid}); print('===== Sortiertitel neu:',d['Name'],'|',d.get('ForcedSortName'),'|',d.get('SortName'),[l.strip() for l in open(M+'Filme/Der Pate (1972)/Der Pate (1972).nfo') if 'sorttitle' in l])
    print('Sortiertitel',[(x['Name'],x.get('ForcedSortName')) for x in (req('GET','/Items/'+m['Id'],{'userId':uid}) for m in items())])
    print('Reihenfolge',[x['Name'] for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie','SortBy':'SortName'})['Items']],[(x['Name']) for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'BoxSet','SortBy':'SortName'})['Items']])
    print('===== Sammlung 303'); info('vorher',b); un(b); info('danach',b); scan(); time.sleep(8); info('nach Scan',b); ref(b); info('alle ersetzen',b)
    for name,q in (('Matrix (1999)',{}),('Hand (2001)',{}),('Bilder (2003)',{'removeLocalImages':'true'}),('Plugin (1999)',{})):
        d='Filme/'+name; i=find(name); print('=====',name); req('POST','/UserPlayedItems/'+i,{'userId':uid})
        f=[x for x in ls(d) if x.endswith('.nfo')][0]; old=rd(d+'/'+f); info('vorher',i); print('   ',ls(d)); un(i,**q); info('danach',i); print('   ',ls(d)); new=rd(d+'/'+f)
        print('    NFO jetzt:'); print('\n'.join('      '+l[:110] for l in new.splitlines()[:40]))
        ref(i); info('alle ersetzen',i); print('    NFO unveraendert',rd(d+'/'+f)==new)
    scan(); time.sleep(5); info('Matrix nach Scan',find('Matrix (1999)'))
    i=find('Matrix (1999)'); r=req('POST','/Items/RemoteSearch/Movie',None,{'ItemId':i,'SearchInfo':{'Name':'Alien','Year':1979}}); req('POST','/Items/RemoteSearch/Apply/'+i,{'replaceAllImages':'true'},r[0]); time.sleep(3); info('wieder identifiziert',i); print('    sorttitle',[l.strip() for f in ls('Filme/Matrix (1999)') if f.endswith('.nfo') for l in open(M+'Filme/Matrix (1999)/'+f) if 'sorttitle' in l]); print('    unmatched in NFO','unmatched' in rd('Filme/Matrix (1999)/'+[x for x in ls('Filme/Matrix (1999)') if x.endswith('.nfo')][0]))
    print('===== Serie'); s=find('Firefly','Series'); e=items('Episode'); info('vorher',s); [info('Folge',x['Id']) for x in e[:2]]; un(s); info('danach',s); [info('Folge',x['Id']) for x in items('Episode')[:2]]; [info('Staffel',x['Id']) for x in items('Season')]
    print(rd('Serien/Firefly/tvshow.nfo')[:700]); print(open([os.path.join(p,f) for p,_,fs in os.walk(M+'Serien') for f in fs if 'E01' in f and f.endswith('.nfo')][0]).read()[:600]); ref(s); info('alle ersetzen',s); info('Folge',items('Episode')[0]['Id'])
    for v in ('true','false'): print('===== isMatched',v,sorted(os.path.basename(x['Path']) for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie,Series','Fields':'Path','isMatched':v})['Items']))
    print('Sammlungen',[(b['Name'],req('GET','/Items',{'userId':uid,'ParentId':b['Id']})['TotalRecordCount']) for b in items('BoxSet')])
    open('/b/ui.json','w').write(json.dumps({'base':base,'id':find('Ui (2005)')}))
