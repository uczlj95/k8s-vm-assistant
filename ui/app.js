const $=id=>document.getElementById(id), main=document.querySelector('main');
const send=(...args)=>chrome.webview.postMessage(args.join('|'));
const encode=s=>{let v='';for(const b of new TextEncoder().encode(s))v+=String.fromCharCode(b);return btoa(v)};
const bytes=s=>Uint8Array.from(atob(s),c=>c.charCodeAt(0));
const names=['master','node1','node2'], panes=new Map();
let active, sync=false, stacked=false;
function status(message){
 const count=[...panes.values()].filter(p=>p.online).length;
 $('count').textContent=count+' / '+panes.size+' 已连接';
 $('sync').disabled=count!==panes.size||count<2;
 if($('sync').disabled)sync=false;
 document.body.classList.toggle('broadcast',sync);
 $('sync').textContent=sync?'同步输入　开 · '+count+' 台':'同步输入　关';
 $('hint').textContent=sync?'所有窗格都会收到按键，请勿输入密码':$('sync').disabled?'所有主机登录后可开启同步':'单独输入 · 可开启同步';
 $('message').textContent=message||(sync?'正在同步输入到所有终端':'当前主机 · '+names[active]);
}
function select(i,focus=true){
 active=i;
 for(const [j,p] of panes)p.el.classList.toggle('selected',i===j);
 $('files').textContent='文件 · '+names[i];
 $('upload').disabled=$('download').disabled=!panes.get(i)?.online;
 updateClipboardButtons();
 if(focus)panes.get(i)?.t.focus();
 status();
}
function updateClipboardButtons(){
 const pane=panes.get(active);
 $('copy').disabled=$('menu-copy').disabled=!pane?.t.hasSelection();
 $('paste').disabled=$('menu-paste').disabled=!pane?.online;
}
function copySelection(i){
 const pane=panes.get(i);
 if(!pane?.t.hasSelection()){status('请先用鼠标选中要复制的文字');return;}
 send('copy',i,encode(pane.t.getSelection()));
}
function requestPaste(i){
 const pane=panes.get(i);
 if(!pane?.online){status('请先连接当前主机');return;}
 pane.t.focus();
 send('paste',i);
}
function pasteText(i,text){
 const pane=panes.get(i);
 if(!pane?.online)return;
 if(!text){status('剪贴板中没有文字');return;}
 pane.t.paste(text);
}
const clipboardMenu=$('clipboard-menu');
function closeClipboardMenu(){clipboardMenu.hidden=true;}
function openClipboardMenu(i,event){
 select(i,false);
 clipboardMenu.hidden=false;
 clipboardMenu.style.left=Math.max(0,Math.min(event.clientX,innerWidth-clipboardMenu.offsetWidth-4))+'px';
 clipboardMenu.style.top=Math.max(0,Math.min(event.clientY,innerHeight-clipboardMenu.offsetHeight-4))+'px';
}
for(const id of ['copy','paste','menu-copy','menu-paste']){
 $(id).addEventListener('mousedown',event=>event.preventDefault());
 $(id).onclick=()=>{
    closeClipboardMenu();
    if(id.endsWith('copy'))copySelection(active);
    else requestPaste(active);
 };
}
document.addEventListener('pointerdown',event=>{
 if(!clipboardMenu.contains(event.target))closeClipboardMenu();
},true);
document.addEventListener('keydown',event=>{
 if(event.key==='Escape'&&!clipboardMenu.hidden){
    closeClipboardMenu();
    event.preventDefault();
    event.stopImmediatePropagation();
    return;
 }
 const pane=panes.get(active);
 if(!pane)return;
 const key=event.key.toLowerCase();
 let action=null;
 if(event.ctrlKey&&event.altKey&&key==='b')action=toggle;
 else if(event.ctrlKey&&!event.altKey&&key==='c'&&(event.shiftKey||pane.t.hasSelection()))
    action=()=>copySelection(active);
 else if(!event.altKey&&((event.ctrlKey&&key==='v')||(event.shiftKey&&key==='insert')))
    action=()=>requestPaste(active);
 if(action){
    event.preventDefault();
    event.stopImmediatePropagation();
    if(!event.repeat)action();
 }
},true);
// Handle browser editing events too, including clipboard requests initiated by the OS.
document.addEventListener('copy',event=>{
 const pane=panes.get(active);
 if(!pane?.t.hasSelection())return;
 event.preventDefault();
 event.stopImmediatePropagation();
 if(event.clipboardData)event.clipboardData.setData('text/plain',pane.t.getSelection());
 else copySelection(active);
},true);
document.addEventListener('paste',event=>{
 const pane=panes.get(active);
 if(!pane?.online)return;
 event.preventDefault();
 event.stopImmediatePropagation();
 if(event.clipboardData)pasteText(active,event.clipboardData.getData('text/plain'));
 else requestPaste(active);
},true);
function toggle(){
 if($('sync').disabled){status('请先连接至少两台主机，并等待全部登录');return}
 if(main.classList.contains('large'))zoom();
 sync=!sync;select(active);
}
function zoom(){
 if(!main.classList.contains('large'))sync=false;
 $('zoom').textContent=main.classList.toggle('large')?'恢复分屏':'放大当前';
 select(active);
}
function connect(i){
 const p=panes.get(i);
 if(p.busy||p.online)return;
 p.busy=true;p.label.textContent='连接中';p.action.textContent='取消';p.login.hidden=true;
 p.fit.fit();send('connect',i,p.t.cols,p.t.rows);
}
function write(i,s,all){
 const data=encode(s);
 for(const [j,p] of panes)if((i===j||all)&&p.online)send('key',j,data);
}
function create(i,address){
 const el=document.createElement('section');
 el.innerHTML='<article><div><strong></strong><small></small></div><span class="grow"></span><em></em><button hidden>首次登录</button><button>连接</button></article><div class="screen"></div>';
 el.querySelector('strong').textContent=names[i];el.querySelector('small').textContent=address;
 const screen=el.querySelector('.screen'),[login,action]=el.querySelectorAll('button');
 const t=new Terminal({cursorBlink:true,fontSize:15,fontFamily:'Consolas, monospace',scrollback:1500,theme:{background:'#0b111c',foreground:'#e1ebfa',cursor:'#73c7ff',selectionBackground:'#365788'}});
 const fit=new FitAddon.FitAddon();t.loadAddon(fit);main.append(el);t.open(screen);
 const p={el,address,t,fit,login,action,label:el.querySelector('em'),online:false,busy:false};
 panes.set(i,p);
 el.onpointerdown=()=>select(i,false);
 t.textarea.addEventListener('focus',()=>select(i,false));
 login.onclick=()=>send('login',i);
 action.onclick=()=>{if(p.online||p.busy){sync=false;status();send('stop',i)}else connect(i)};
 t.onTitleChange(title=>{
   if(title!=='K8SLAB_READY'||!p.busy)return;
   p.online=true;p.busy=false;p.label.textContent='已连接';p.label.className='ok';action.textContent='断开';
   select(active,false);
 });
 t.onData(data=>{if(p.online)write(i,data,sync&&active===i)});
 t.onResize(size=>send('resize',i,size.cols,size.rows));
 t.onSelectionChange(()=>{if(active===i)updateClipboardButtons();});
 screen.addEventListener('contextmenu',event=>{event.preventDefault();event.stopImmediatePropagation();openClipboardMenu(i,event);},true);
 p.observer=new ResizeObserver(()=>{if(screen.clientWidth&&screen.clientHeight)fit.fit()});p.observer.observe(screen);
}
chrome.webview.addEventListener('message',e=>{
 const [op,id,value]=e.data.split('|'),i=Number(id),p=panes.get(i);
 if(op==='nodes'){
    const list=e.data.split('|').slice(1);
    sync=false;main.classList.remove('large');$('zoom').textContent='放大当前';
    for(const [j,item] of panes)if(item.address!==list[j]){item.observer.disconnect();item.t.dispose();item.el.remove();panes.delete(j)}
    list.forEach((addr,j)=>{if(addr&&!panes.has(j))create(j,addr);if(addr)main.append(panes.get(j).el)});
    $('layout').disabled=panes.size!==3;main.style.setProperty('--n',panes.size);main.classList.toggle('stack',stacked&&panes.size===3);
    select(list.findIndex(Boolean));requestAnimationFrame(()=>{for(const j of panes.keys())connect(j)});
 }else if(op==='error'||op==='notice')status(id);
 else if(p){
   if(op==='data')p.t.write(bytes(value));
   if(op==='paste')pasteText(i,new TextDecoder().decode(bytes(value)));
   if(op==='end'){
     sync=false;p.online=p.busy=false;p.label.textContent='未连接';p.label.className='';p.action.textContent='连接';p.login.hidden=false;
     p.t.writeln('\r\n\x1b[33m连接已结束。首次使用请点「首次登录」，已授权请点「连接」。\x1b[0m');
     select(active,false);status(names[i]+' 已断开，同步输入已关闭');
   }
 }
});
$('sync').onclick=toggle;$('zoom').onclick=zoom;
$('settings').onclick=()=>{sync=false;status();send('settings')};
$('all').onclick=()=>{for(const i of panes.keys())connect(i)};
$('layout').onclick=()=>{if(main.classList.contains('large'))zoom();stacked=!stacked;main.classList.toggle('stack',stacked&&panes.size===3);select(active)};
$('clear').onclick=()=>{panes.get(active).t.clear();select(active)};
for(const op of ['upload','download'])$(op).onclick=()=>{sync=false;status();send(op,active)};
send('init');
