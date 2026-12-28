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



import os
def boxsets(when):
    print('=====',when)
    for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'BoxSet','Fields':'Path,ProviderIds,Overview'})['Items']:
        im=[(i['ImageType'],os.path.basename(i['Path']),i.get('Size')) for i in req('GET','/Items/%s/Images'%x['Id'])]
        print('  ',x['Name'],x['Id'][:6],x.get('ProviderIds'),'| Plot',(x.get('Overview') or '')[:60],'|',im)
def lib(n,ct,path): req('POST','/Library/VirtualFolders',{'name':n,'collectionType':ct,'refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':path}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'AutomaticallyAddToCollection':True}})
step=sys.argv[3] if len(sys.argv)>3 else ''
if mode=='setup':
    lib('Filme','movies','/media/Filme')
    r=req('POST','/Items/RemoteSearch/BoxSet',None,{'SearchInfo':{'Name':'303','MetadataLanguage':'de'}})
    print('===== Suche nach 303 bei TheMovieDb:',[(x['Name'],x['ProviderIds']) for x in r][:8])
scan(); time.sleep(20); boxsets(step+' Scan 1')
if mode!='setup':
    scan(); time.sleep(15); boxsets(step+' Scan 2')
    b=[x for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'BoxSet'})['Items'] if x['Name']!='x']
    if step=='plus':
        for x in b: req('POST','/Items/%s/Refresh'%x['Id'],{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'FullRefresh','ReplaceAllMetadata':'true','ReplaceAllImages':'true'})
        time.sleep(15); boxsets('Sammlung: alle Metadaten und Bilder ersetzen')
        for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie'})['Items']: req('POST','/Items/%s/Refresh'%x['Id'],{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'Default','ReplaceAllMetadata':'false'})
        time.sleep(15); scan(); time.sleep(15); boxsets('Filme aktualisiert (fehlende Metadaten), dann Scan')
    if step=='loeschen':
        for x in b: req('DELETE','/Items/'+x['Id'])
        time.sleep(3); boxsets('geloescht'); scan(); time.sleep(15); boxsets('Scan danach')
        print('Filme',[(os.path.basename(m['Path'])) for m in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie','Fields':'Path'})['Items']])
