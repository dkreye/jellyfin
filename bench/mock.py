import http.server,ssl,json,re,urllib.parse,threading,zlib,struct,time
def png():
    w=h=600; raw=b''.join(b'\0'+bytes([90,40,120])*w for _ in range(h)); k=lambda t,d: struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    return b'\x89PNG\r\n\x1a\n'+k(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+k(b'IDAT',zlib.compress(raw))+k(b'IEND',b'')
P=png(); B='https://api.theporndb.net'
def scene(u): return {'id':u,'_id':1,'title':'Online '+u,'description':'Text','rating':0,'trailer':None,'date':'2020-05-01','site':{'id':1,'uuid':'s','name':'Studio','logo':B+'/img/logo.png','parent_id':None,'network_id':None},'performers':[],'directors':[],'tags':[{'id':1,'name':'Tag'}],'poster':B+'/img/p.png','background':{'large':B+'/img/b.png'},'background_back':{},'posters':{'large':B+'/img/p.png'}}
class H(http.server.BaseHTTPRequestHandler):
    protocol_version='HTTP/1.1'
    def do_GET(s):
        u=urllib.parse.urlparse(s.path); q=urllib.parse.parse_qs(u.query); print(time.strftime('%H:%M:%S'),s.path[:200],flush=True)
        if u.path.startswith('/img/'): d=P; t='image/png'
        else:
            t='application/json'; p=u.path.strip('/').split('/')
            if len(p)==1 and p[0]=='scenes':
                m=re.search(r'([PQS]\d)-(\w+)',q.get('parse',[''])[0]); r={'data':[scene(m[0])] if m else []}
            elif len(p)==2 and p[0]=='scenes': r={'data':scene(p[1])}
            else: r={'data':[]}
            d=json.dumps(r).encode()
        s.send_response(200); s.send_header('Content-Type',t); s.send_header('Content-Length',str(len(d))); s.end_headers(); s.wfile.write(d)
    def log_message(s,*a): pass
h=http.server.ThreadingHTTPServer(('0.0.0.0',443),H); c=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); c.load_cert_chain('/b/tls/s.pem','/b/tls/s.key'); h.socket=c.wrap_socket(h.socket,server_side=True); h.serve_forever()
