exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
def w(p,x=''): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); open('/b/'+p,'w').write(x)
def v(p): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); shutil.copy('/b/v.mkv','/b/'+p)
for n in ('Alpha (2001)','Gamma (2003)','Zeta (2006)','Doku (2007)'): v(f'Filme/{n}/{n}.mkv')
w('NurOrdner/Alpha (2001).link'); w('NurDatei/Alpha (2001).mkv.link')
w('Zwei1/Alpha (2001).link'); v('Zwei2/Pi (2011)/Pi (2011).mkv')
w('Tief/Kino/Alpha (2001).link'); w('Tief/Kino/Gamma (2003).mkv.link'); v('Schutz/Real (2019)/Real (2019).mkv'); w('Schutz/Alpha (2001).link'); v('Extras/Duo (2013)/featurettes/Eigen.mkv')
v('Extras/Echt (2010)/Echt (2010).mkv'); w('Extras/Echt (2010)/featurettes/Bonus.mkv.link','Zeta (2006).mkv'); w('Extras/Echt (2010)/featurettes/Bonus2.mkv.link','Doku (2007).mkv')
v('Extras/Mehr (2012)/Mehr (2012).mkv'); w('Extras/Mehr (2012)/featurettes/Bonus.mkv.link','Zeta (2006).mkv'); v('Extras/Mehr (2012)/featurettes/Eigen.mkv')
v('Extras/Duo (2013)/Duo (2013) {edition-Kino}.mkv'); v('Extras/Duo (2013)/Duo (2013) {edition-Lang}.mkv'); w('Extras/Duo (2013)/featurettes/Bonus.mkv.link','Zeta (2006).mkv')
v('Versionen/Ver (2014)/Ver (2014) - 1080p.mkv'); w('Versionen/Ver (2014)/Ver (2014) - 2160p.mkv.link','Zeta (2006).mkv')
v('Versionen/Teil (2015)/Teil (2015) - pt1.mkv'); w('Versionen/Teil (2015)/Teil (2015) - pt2.mkv.link','Zeta (2006).mkv')
v('Versionen/Satz (2016)/Satz (2016).mkv'); w('Versionen/Satz (2016)/Satz (2016).nfo','<movie>\n  <title>Satz</title>\n  <set><name>Reihe</name></set>\n</movie>\n'); w('Mit/Satz (2016).link'); w('Mit/Gamma (2003).link'); v('Mit/Pur (2018)/Pur (2018).mkv')
w('Heim/2020/Clip.mkv.link','Zeta (2006).mkv'); w('Heim/Alpha (2001).link'); v('Heim/2021/Da.mkv')
LB=[('Filme','movies',['Filme'],False),('NurOrdner','movies',['NurOrdner'],False),('NurDatei','movies',['NurDatei'],False),('Tief','movies',['Tief'],False),('Schutz','movies',['Schutz'],False),('Zwei','movies',['Zwei1','Zwei2'],False),('Extras','movies',['Extras'],False),('Versionen','movies',['Versionen'],False),('Mit','movies',['Mit'],True),('Heim','homevideos',['Heim'],False)]
for n,t,ps,rt in LB:
    c('POST',f'/Library/VirtualFolders?name={n}&collectionType={t}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+p} for p in ps],'EnableRealtimeMonitor':rt,'SaveLocalMetadata':n=='NurDatei','MetadataSavers':['Nfo'] if n=='NurDatei' else [],'AutomaticallyAddToCollection':True,'TypeOptions':[{'Type':t,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]} for t in ('Movie','Video')]}})
L={x['Name']:x['ItemId'] for x in c('GET','/Library/VirtualFolders')}
def show(wo):
    for n in L:
        r=[]
        for i in c('GET',f'/Items?userId={U}&ParentId={L[n]}&Recursive=true&Fields=Path,MediaSources&SortBy=Path&collapseBoxSetItems=false')['Items']:
            e=[x['Name'] for x in c('GET',f"/Items/{i['Id']}/SpecialFeatures?userId={U}")]
            r.append(f"{i['Type']}:{i['Name']}:{len(i.get('MediaSources',[]))}V{i.get('PartCount') or ''}"+(f":{e}" if e else ''))
        print('LW',wo,'|',n,len(r),r,flush=True)
    for s in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=BoxSet')['Items']: print('LW',wo,'| SET',s['Name'],[x['Path'] for x in c('GET',f"/Items?userId={U}&ParentId={s['Id']}&Fields=Path")['Items']])
scan(); scan(); show('Anfang')
def weg(ok):
    for lb in os.listdir('/b'):
        for d,_,fs in os.walk('/b/'+lb):
            for f in fs:
                if f.endswith('.link') and ok(d+'/'+f): os.remove(d+'/'+f); print('LW weg',d+'/'+f)
weg(lambda p:'/Mit/' in p); time.sleep(100); show('nur Ueberwachung')
weg(lambda p:'Bonus2' not in p); shutil.rmtree('/b/Tief/Kino'); shutil.move('/b/Schutz/Real (2019)','/b/weg'); print('LW leer',[(n,os.listdir('/b/'+n)) for n in ('Tief','Schutz','NurOrdner','Zwei1')])
for k in (1,2): scan(); show(f'geloescht, Scan {k}')
shutil.move('/b/weg','/b/Schutz/Real (2019)'); w('NurOrdner/Gamma (2003).link'); weg(lambda p:'Bonus2' in p); scan(); show('letzter Extra')
print('LW',os.popen("docker logs jf 2>&1 | grep -i 'inaccessible\\|Error' | grep -v playlists | head -20").read().replace('\n','\nLW '))
print('LW fertig')
