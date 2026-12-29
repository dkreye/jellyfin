exec(open('bench/strict.py').read().split("scan(); out('Scan')")[0])
O='/b/nfoout'
def files(w):
    print('ST DATEIEN',w)
    for p in sorted(glob.glob(O+'/**/*',recursive=True)):
        if os.path.isfile(p): print('ST   ',p[len(O):],'|',re.sub(r'\s+',' ',open(p).read())[:420])
def edit(i,**k):
    x=c('GET',f'/Users/{U}/Items/{i}'); x.update(k); print('ST Edit',c('POST',f'/Items/{i}',x))
def one(i,alles='false'): c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode=Default&MetadataRefreshMode=FullRefresh&ReplaceAllMetadata={alles}'); time.sleep(8)
orig={p:open(p).read() for p in glob.glob('/b/ro/**/*.nfo',recursive=True)}
scan(); out('Scan'); files('Scan')
i=find('Filme/Eigener')['Id']; print('ST Apply',c('POST',f"/Items/RemoteSearch/Apply/{i}?replaceAllImages=false",{'Name':'Fight Club','ProviderIds':{'Tmdb':'550'},'SearchProviderName':'TheMovieDb'}))
m=find('Filme/Metropolis')['Id']; print('ST Unmatch',c('POST',f"/Items/{m}/Unmatch"))
t=find('Filme/Titanic')['Id']; edit(t,Name='Von Hand',Tags=['topic-Test'])
files('Identifiziert, aufgehoben, bearbeitet'); out('danach')
for k in (i,m,t): one(k,'true')
scan(); out('Alles ersetzt und Scan'); files('unveraendert?')
print('ST ORIGINALE unveraendert',all(open(p).read()==x for p,x in orig.items()))
# Der Benutzer aendert im Ausgangsordner, dann uebernimmt er
p=glob.glob(O+'/ro/Filme/Titanic*/*.nfo')[0]; x=open(p).read(); open(p,'w').write(x.replace('Von Hand','Im Ausgang')); os.utime(p,(time.time()+180,)*2); scan(); print('ST Ausgang geaendert',c('GET',f'/Items/{t}?userId={U}')['Name'])
for p in glob.glob(O+'/ro/**/*.nfo',recursive=True): shutil.copy2(p,'/b/ro/'+p[len(O)+4:]); os.remove(p)
scan(); out('Uebernommen'); one(t,'true'); one(m,'true'); out('und aktualisiert'); files('Ende')
