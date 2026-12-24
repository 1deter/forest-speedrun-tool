"""port 5099: takes speedrun.com's calls and never answers; logs the request line"""
import socket,threading,time
s=socket.socket(); s.bind(("127.0.0.1",5099)); s.listen(20); K=[]
while True:
    c,_=s.accept(); K.append(c); l=c.recv(4000).split(b"\r\n")[0].decode("latin1"); open("../gw/hang.txt","a").write(time.strftime("%H:%M:%S ")+l+"\n")
