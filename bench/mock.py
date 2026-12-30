import http.server,ssl,json,re,urllib.parse,threading,zlib,struct,time
def png(w=600,h=600):
    raw=b''.join(b'\0'+bytes([90,40,120])*w for _ in range(h)); k=lambda t,d: struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    return b'\x89PNG\r\n\x1a\n'+k(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+k(b'IDAT',zlib.compress(raw))+k(b'IEND',b'')
P=png(); HOCH=png(400,600); QUER=png(800,450); B='https://api.theporndb.net'
def scene(u,title=None,site='Lubed',date='2016-10-20',perf=('Crystal Rae','Jada Stevens'),h=None): return {'id':u,'_id':1,'title':title or 'Oiled In The Gym! '+u[-6:],'description':'Text','rating':0,'trailer':None,'date':date,'site':{'id':1,'uuid':'s','name':site,'logo':B+'/img/logo.png','parent_id':None,'network_id':None},'performers':[{'id':'p'+n[:3],'_id':1,'name':n,'face':None,'image':None,'parent':None,'extras':{'gender':'Female'}} for n in perf],'directors':[{'id':'r1','name':'Regie Person'}],'tags':[{'id':1,'name':'Tag'}],'poster':B+'/img/p.png','background':{'large':B+('/img/hoch.png' if 'Dabei' in u else '/img/quer.png' if 'Anal' in u else '/img/b.png')},'background_back':{},'posters':{'large':B+'/img/p.png'},'hashes':[{'hash':h,'type':'OSHASH','duration':20}] if h else []}
def bad(t): return [scene('falsch-studio',t,'Anderes Studio'),scene('falsch-datum',t,date='2016-10-21'),scene('falsch-szene','Etwas voellig anderes',perf=('Fremde Person',))]
ALL={}
def find(q,h):
    n=re.sub('[^a-z0-9]','',q.lower())
    if 'oillatex' in n:
        w=[x for x in ('Amateur','Hasch','Dabei','Anal') if x.lower() in n][0]; d='2022-08-01'
        r=[scene('oil-2-'+w,w+'. Oil. Latex. 2','Studio',d,('Wer',),h if w=='Hasch' else None),scene('oil-3-'+w,w+'. Oil. Latex. III','Studio',d,('Wer',)),scene('oil-4-'+w,w+'. Oil. Latex. Vol. 4 (2022)','Studio',d,('Wer',))]
        if w in ('Dabei','Anal'): r.append(scene('oil-1-'+w,w+'.Oil.Latex.','Studio',d,('Wer',)))
    elif re.match('twin[a-g]',n.split('zwilling')[-1]) or 'zwilling' in n:
        k=re.search('zwilling([a-g])',n); second=not h
        def tw(site,hh=None,net=None,title=None,perf=('Riley Nixon','Tommy Pistol')):
            x=scene(site.replace(' ','').lower()+'-'+kk,title or 'Zwilling '+kk+' Wants Something',site,'2017-01-04',perf,hh); x['site']['network']={'id':9,'name':net} if net else None; x['site']['network_id']=9 if net else None; return x
        kk=k[1].upper()
        if kk=='A': r=[tw('Teenage Anal Sluts',h),tw('Analized',h)]
        elif kk=='C': r=[tw('Teenage Anal Sluts',None,'Analized'),tw('Analized')]
        elif kk=='D': r=[tw('Teenage Anal Sluts',h)]
        elif kk=='E': r=[tw('Analized',h),tw('Teenage Anal Sluts',h)]
        elif kk=='F': r=[tw('Teenage Anal Sluts',None,'Analized',title='Ganz andere Worte hier'),tw('Analized',title='Ganz andere Worte hier')]
        else: r=[tw('Teenage Anal Sluts',h)]
    elif n.startswith('analized20170104'): r=[scene('teenageanalsluts-B','Zwilling B Wants Something','Teenage Anal Sluts','2017-01-04',('Riley Nixon',)),scene('analized-B','Zwilling B Wants Something','Analized','2017-01-04',('Riley Nixon',)),scene('analized-x','Voellig andere Szene','Analized','2017-01-04',('Fremde Person',))]
    elif 'zweitstudio' in n: r=[] if 'suche' in n else bad('x')+[scene('ok-T6','Zweite Suche',site='Zweitstudio')]
    elif 'hashfall' in n: r=bad('Hashfall')+[scene('ok-T4','Ganz anderer Name','Egal','2001-01-01',('Wer',),h)]
    elif 'darsteller' in n: r=bad('Darsteller')+[scene('ok-T2','Voellig neu betitelt')]
    elif 'niemand' in n: r=bad('Niemand')
    elif 'woodman' in n or 'wakeup' in n: r=bad('Aliasfall')+[scene('ok-T5','Aliasfall','Woodman Casting X')]
    elif 'ohnedatumgenau' in n: r=[scene('falsch-aehnlich','Ohne Datum Genauso')]+[scene('ok-T7','Ohne Datum Genau')]
    elif 'ohnedatum' in n: r=[scene('falsch-aehnlich','Ohne Datum Genau')]
    else:
        m=re.search(r'oiledinthegym([pqst]\d[a-z]+?)(mkv)?$',n); r=bad('Oiled in the Gym')+([scene('ok-'+m[1])] if m else [])
    for x in r: ALL[x['id']]=x
    return r
class H(http.server.BaseHTTPRequestHandler):
    protocol_version='HTTP/1.1'
    def do_GET(s):
        u=urllib.parse.urlparse(s.path); q=urllib.parse.parse_qs(u.query); print(time.strftime('%H:%M:%S'),s.path[:200],flush=True)
        if u.path.startswith('/img/'): d=HOCH if 'hoch' in u.path else QUER if 'quer' in u.path else P; t='image/png'
        elif u.path.startswith('/repo/'): d=open('/b'+u.path,'rb').read(); t='application/json' if u.path.endswith('.json') else 'application/zip'
        else:
            t='application/json'; p=u.path.strip('/').split('/')
            if len(p)==1 and p[0]=='scenes' and 'latex' in q.get('parse',[''])[0].lower(): r={'data':[]}
            elif len(p)==1 and p[0]=='scenes':
                r={'data':find(q.get('parse',[''])[0],q.get('hash',[''])[0])}
            elif len(p)==1 and p[0]=='movies' and 'latex' in q.get('parse',[''])[0].lower(): r={'data':find(q['parse'][0],q.get('hash',[''])[0])}
            elif len(p)==1 and p[0] in ('jav','movies'):
                n=re.sub('[^a-z0-9]','',q.get('parse',[''])[0].lower()); r={'data':[scene(p[0]+'-fremd1','Fremd eins '+p[0],'Fremdes Studio','2017-01-04',('Wer',)),scene(p[0]+'-fremd2','Fremd zwei '+p[0],'Noch eins','2017-01-04',('Wer',))]+([scene(p[0]+'-echt','Echter Film',p[0]+' Studio','2018-05-06',('Wer',))] if 'echterfilm' in n else [])}
            elif len(p)==2 and p[1].startswith('ohne'): r={'data':scene(p[1],site='')}
            elif len(p)==2 and p[0] in ('scenes','movies','jav'): r={'data':ALL.get(p[1]) or (scene(p[1],site='Zweitstudio') if p[1].startswith('zweit') else scene(p[1]))}
            elif len(p)==2 and p[0]=='performers': r={'data':{'id':p[1],'_id':1,'name':'Crystal Rae','disambiguation':None,'Bio':'Text zur Person.','aliases':[],'face':None,'image':None,'posters':[],'extras':{'birthday':'1994-03-12','birthplace':'Prag','measurements':'34C-25-36','tattoos':'Rose','piercings':None}}}
            else: r={'data':[]}
            d=json.dumps(r).encode()
        s.send_response(200); s.send_header('Content-Type',t); s.send_header('Content-Length',str(len(d))); s.end_headers(); s.wfile.write(d)
    def log_message(s,*a): pass
h=http.server.ThreadingHTTPServer(('0.0.0.0',443),H); c=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); c.load_cert_chain('/b/tls/s.pem','/b/tls/s.key'); h.socket=c.wrap_socket(h.socket,server_side=True); h.serve_forever()
