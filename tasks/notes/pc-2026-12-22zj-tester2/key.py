"""key.py <vk hex> [..]: key presses POSTED to copy 2's own window"""
import click,sys,time
SC={0x26:0x148,0x28:0x150,0x1b:1,0x20:0x39,0x0d:0x1c}
def key(h,vk,hold=.08,wait=.3):
    sc=SC.get(vk) or click.u.MapVirtualKeyW(vk,0); l=1|((sc&0xff)<<16)|((sc>>8)<<24)
    click.u.PostMessageW(h,0x100,vk,l); time.sleep(hold); click.u.PostMessageW(h,0x101,vk,l|0xC0000000); time.sleep(wait)
if __name__=="__main__":
    click.alone_free(); h,_=click.window()
    for a in sys.argv[1:]: key(h,int(a,16))
    print("sent",sys.argv[1:])
def text(h,s):
    for ch in s: click.u.PostMessageW(h,0x102,ord(ch),1); time.sleep(.05)
def hold(h,vk,secs):
    sc=SC.get(vk) or click.u.MapVirtualKeyW(vk,0); l=1|((sc&0xff)<<16)|((sc>>8)<<24)
    click.u.PostMessageW(h,0x100,vk,l); time.sleep(secs); click.u.PostMessageW(h,0x101,vk,l|0xC0000000)
