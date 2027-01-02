import urllib.request,urllib.error
exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
def w(p,x=''): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); open('/b/'+p,'w').write(x)
def v(p): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); shutil.copy('/b/v.mkv','/b/'+p)
def film(lb,n,t,y,ed=None,i=None,vs=('',)):
    for s in vs: v(f'{lb}/{n}/{n}{s}.mkv')
    for s in vs: w(f'{lb}/{n}/{n}{s}.nfo',f'<movie>\n  <title>{t}</title>\n  <year>{y}</year>\n'+(f'  <edition>{ed}</edition>\n' if ed else '')+(f'  <uniqueid type="{i[0]}" default="true">{i[1]}</uniqueid>\n' if i else '')+'</movie>\n')
film('Filme','Alpha (2001)','Alpha',2001,None,('tmdb','11')); film('Filme','Alpha (2001) DC','Alpha',2001,'Directors Cut',('tmdb','11')); film('Filme','Alpha (2001) {edition-Lang}','Alpha',2001,None,('tmdb','11'),(' - 1080p',' - 2160p'))
v('Filme/Alpha (2001)/trailers/Trailer A.mkv'); v('Filme/Alpha (2001) DC/featurettes/Making.mkv'); v('Filme/Alpha (2001) DC/trailers/Trailer DC.mkv'); v('Filme/Alpha (2001) {edition-Lang}/behind the scenes/Kulissen.mkv')
film('Filme','Beta (2002)','Beta',2002,None,('imdb','tt22')); film('Filme','Beta (2002) X','Beta',2002,'X',('imdb','tt22')); v('Filme/Beta (2002) X/featurettes/Nur X.mkv')
film('Filme','Ohne (2003)','Ohne',2003); film('Filme','Ohne (2003) X','Ohne',2003,'X'); v('Filme/Ohne (2003)/featurettes/Allein.mkv')
film('Andere','Alpha (2001)','Alpha',2001,None,('tmdb','11'))
for n in ('Filme','Andere'):
    c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':t,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]} for t in ('Movie','Video')]}})
L={x['Name']:x['ItemId'] for x in c('GET','/Library/VirtualFolders')}
def items(n): return c('GET',f'/Items?userId={U}&ParentId={L[n]}&Recursive=true&IncludeItemTypes=Movie&Fields=Path&SortBy=Path&collapseBoxSetItems=false')['Items']
def show(wo):
    for n in L:
        for i in items(n):
            t0=time.time(); d=c('GET',f"/Items/{i['Id']}?userId={U}"); ms=int((time.time()-t0)*1000)
            tr=c('GET',f"/Items/{i['Id']}/LocalTrailers?userId={U}"); sf=c('GET',f"/Items/{i['Id']}/SpecialFeatures?userId={U}")
            ed=c('GET',f"/Movies/{i['Id']}/Editions?userId={U}")['Items']
            print('LW',wo,'|',n,'|',os.path.basename(os.path.dirname(i['Path'])),'| Trailer',d.get('LocalTrailerCount'),[x['Name'] for x in tr],'| Extras',d.get('SpecialFeatureCount'),[x['Name'] for x in sf],'| Editionen',[x.get('Edition') for x in ed],'|',ms,'ms',flush=True)
scan(); scan(); show('1')
scan(); show('2')
# gesehen gilt gemeinsam
al=[i for i in items('Filme') if i['Name']=='Alpha']; x=c('GET',f"/Items/{al[0]['Id']}/SpecialFeatures?userId={U}")[0]; c('POST',f"/UserPlayedItems/{x['Id']}?userId={U}")
print('LW gesehen',[i['Path'] for i in al]); print('LW gesehen',[[ (e['Name'],e['UserData']['Played']) for e in c('GET',f"/Items/{i['Id']}/SpecialFeatures?userId={U}")] for i in al])
shutil.rmtree('/b/Filme/Alpha (2001) DC'); scan(); show('DC weg')
print('LW',os.popen("docker logs jf 2>&1 | grep '\\[ERR\\]' | head -20").read().replace('\n','\nLW '))
print('LW fertig')
