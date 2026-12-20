"""Single-use local Freefall session. Only the UI can release the pending press."""
import asyncio, os, secrets, sys, tempfile
from pathlib import Path
from freefall.config import Config
from freefall.server import Hub
from freefall.providers.fake import FakeProvider
from freefall.commands import element_name, element_role
from websockets.asyncio.server import serve

async def run(root):
    token = secrets.token_hex(32)
    hub = Hub(Config(provider='fake:scripted', decider='local', stt='fake:search',
                     data_dir=root/'data'), owner_token=token)
    original = FakeProvider.stream
    used = False
    finish = asyncio.Event()
    release = asyncio.Event()
    async def plan(self, *args, **kwargs):
        nonlocal used
        self.scripts = ['done "stop"\n']
        if not used:
            used = True
            session, = list(hub.sessions)
            table = session.elements.latest
            if table:
                hits = [(i,e) for i,e in table.elements.items() if e.get('id')=='num7Button']
                if len(hits)==1:
                    i,e = hits[0]
                    if 'probe' in sys.argv:
                        print(element_role(e),element_name(e),e.get('enabled'), flush=True)
                    if element_role(e)=='button' and element_name(e).lower() in ('sept','seven','7') and e.get('enabled',True):
                        print('READY',flush=True)
                        await release.wait()
                        if not finish.is_set() and session.elements.latest is table and 'probe' not in sys.argv:
                            print('SENT',flush=True)
                            self.scripts = [f'press #{int(i)}\ndone "seven"\n']
        async for part in original(self,*args,**kwargs):
            yield part
    FakeProvider.stream = plan
    async def control():
        while True:
            line = await asyncio.to_thread(sys.stdin.readline)
            if line.strip()!='GO':
                finish.set()
                release.set()
                return
            release.set()
    async with serve(hub.websocket,'127.0.0.1',0,max_size=8<<20,origins=[None]) as srv:
        url = f'ws://127.0.0.1:{srv.sockets[0].getsockname()[1]}/v1/session'
        env = dict(os.environ, FREEFALL_OWNER_TOKEN=token,FREEFALL_OWNER_BRAIN=url,USERPROFILE=str(root))
        env.pop('FREEFALL_FAKE_SCRIPT_FILE',None)
        client = Path(sys.executable).parents[2]/'bin/freefall-windows.exe'
        p = await asyncio.create_subprocess_exec(str(client),'--brain',url,'--private','CalculatorApp',
            '--mode','background','--seconds','14','--yes','--text','Press only the digit 7 once',
            env=env,stdin=asyncio.subprocess.DEVNULL,stdout=asyncio.subprocess.DEVNULL,
            stderr=asyncio.subprocess.DEVNULL,creationflags=0x08000000)
        try:
            await asyncio.wait([asyncio.create_task(control()),asyncio.create_task(p.wait())],
                               timeout=15,return_when=asyncio.FIRST_COMPLETED)
        finally:
            if p.returncode is None:
                p.kill()
            await p.wait()
            print('END',flush=True)
if __name__=='__main__':
    with tempfile.TemporaryDirectory() as temp:
        asyncio.run(run(Path(temp)))

