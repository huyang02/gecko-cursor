// Build a looping GIF from the same renderer as the Windows app. Node 18+, no packages.
const fs = require('node:fs');
const zlib = require('node:zlib');
function exportGif(prefix,frames,filename) {
  const w = 600, h = 390;
  function read(index) {
    const b=fs.readFileSync('.build/'+prefix+index+'.png');
    if(b[25]!==6||b[24]!==8||b.readUInt32BE(16)!==w||b.readUInt32BE(20)!==h)
      throw Error('Expected RGBA PNG');
    const chunks=[];
    for(let i=8;i<b.length;) {
      const n=b.readUInt32BE(i);
      if(b.toString('ascii',i+4,i+8)==='IDAT') chunks.push(b.subarray(i+8,i+8+n));
      i+=n+12;
    }
    const raw=zlib.inflateSync(Buffer.concat(chunks)), out=Buffer.alloc(w*h*4);
    for(let y=0,j=0,p=0;y<h;y++) {
      const filter=raw[j++];
      for(let i=0;i<w*4;i++,p++) {
        const a=i>=4?out[p-4]:0, b=y?out[p-w*4]:0, c=y&&i>=4?out[p-w*4-4]:0;
        let predictor=0;
        if(filter===1) predictor=a;
        if(filter===2) predictor=b;
        if(filter===3) predictor=(a+b)>>1;
        if(filter===4) {
          const da=Math.abs(b-c),db=Math.abs(a-c),dc=Math.abs(a+b-2*c);
          predictor=da<=db&&da<=dc?a:db<=dc?b:c;
        }
        out[p]=raw[j++]+predictor;
      }
    }
    return out;
  }
  const histogram=new Map();
  function rgb(b,i) {return (b[i]<<16)|(b[i+1]<<8)|b[i+2];}
  for(let i=0;i<frames;i+=7) {
    const b=read(i);
    for(let j=0;j<b.length;j+=4) {
      const c=rgb(b,j);
      histogram.set(c,1+(histogram.get(c)||0));
    }
  }
  const colors=Array.from(histogram.keys()).sort((x,y)=>histogram.get(y)-histogram.get(x));
  const palette=[], cache=new Map();
  function nearest(c) {
    let diff=1e9,index=0;
    for(let i=0;i<palette.length;i++) {
      const a=palette[i];
      const d=((a>>16)-(c>>16))**2+((a>>8&255)-(c>>8&255))**2+((a&255)-(c&255))**2;
      if(d<diff) {diff=d;index=i;}
    }
    return [index,diff];
  }
  for(const limit of [160,55,12,0]) for(const color of colors) {
    if(palette.length===256) break;
    if(nearest(color)[1]>limit) palette.push(color);
  }
  const data=[];
  function bytes(...a) {data.push(Buffer.from(a));}
  function str(s) {data.push(Buffer.from(s,'ascii'));}
  function word(n) {bytes(n,n>>8);}
  str('GIF89a');word(w);word(h);bytes(247,0,0);
  for(let i=0;i<256;i++) {
    const c=palette[i]||0;
    bytes(c>>16,c>>8,c);
  }
  bytes(33,255,11);str('NETSCAPE2.0');bytes(3,1,0,0,0);
  function compress(pixels) {
    const dict=new Map(), buffer=[];
    let bits=9,next=258,held=0,n=0;
    function code(value) {
      held|=value<<n;n+=bits;
      while(n>=8) {buffer.push(held&255);held>>>=8;n-=8;}
    }
    code(256);
    let prefix=pixels[0];
    for(let i=1;i<pixels.length;i++) {
      const k=pixels[i], pair=prefix*256+k;
      if(dict.has(pair)) {prefix=dict.get(pair);continue;}
      code(prefix);
      if(next===1<<bits&&bits<12) bits++;
      if(next<4096) dict.set(pair,next++);
      else {code(256);bits=9;next=258;dict.clear();}
      prefix=k;
    }
    code(prefix);
    if(next===1<<bits&&bits<12) bits++;
    code(257);
    if(n) buffer.push(held);
    for(let i=0;i<buffer.length;i+=255) {
      const block=buffer.slice(i,i+255);
      bytes(block.length,...block);
    }
    bytes(0);
  }
  for(let i=0;i<frames;i++) {
    const b=read(i), pixels=Buffer.alloc(w*h);
    for(let j=0;j<pixels.length;j++) {
      if((j%w===0||j%w===w-1||j<w||j>=w*(h-1))&&rgb(b,4*j)!==rgb(b,0))
        throw Error('Preview clipped on frame '+i);
      const c=rgb(b,4*j);
      if(!cache.has(c)) cache.set(c,nearest(c)[0]);
      pixels[j]=cache.get(c);
    }
    bytes(33,249,4,4,4,0,0,0,44);
    word(0);word(0);word(w);word(h);bytes(0,8);
    compress(pixels);
  }
  bytes(59);
  fs.writeFileSync(filename,Buffer.concat(data));
}
exportGif('f',200,'Mochi3D.gif');
exportGif('c',150,'Circle3D.gif');
