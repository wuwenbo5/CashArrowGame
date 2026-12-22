from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
import json, time
class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args): pass
    def do_GET(self):
        if self.path.startswith('/slow'): time.sleep(2.5)
        code = 503 if self.path.startswith('/error') else 200
        body = json.dumps({'code': code, 'data': {'value': 42, 'adjustToken': 'fake-token'}}).encode()
        try:
            self.send_response(code)
            self.send_header('Content-Type','application/json')
            self.send_header('Content-Length',str(len(body)))
            self.end_headers()
            self.wfile.write(body)
        except (BrokenPipeError, ConnectionResetError): pass
    def do_POST(self):
        self.rfile.read(int(self.headers.get('Content-Length', '0')))
        self.do_GET()
ThreadingHTTPServer(('127.0.0.1', 18097), Handler).serve_forever()
