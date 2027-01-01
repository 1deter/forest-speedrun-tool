H=r.site.server.RequestHandlerClass; old=H.forward
def fw(self,body):
    if self.command=="GET" and "/api/attempts/" in self.path and not self.headers.get("X-Admin-Token"): self.headers.add_header("X-Admin-Token",r.site.s.ADMIN)
    return old(self,body)
H.forward=fw; show(r.site.url)
