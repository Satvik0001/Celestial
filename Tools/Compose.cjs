// Paper Moons · original 6/8 miniature. Run with node Tools/Compose.cjs to render the Unity clips.
const fs = require("node:fs"), path = require("node:path");
const rate = 32000, tau = 2*Math.PI, {sin,cos,exp,pow,round} = Math;
let seed = 24967, samples;
const noise = () => ((seed = Math.imul(seed,1664525)+1013904223 >>> 0) / 2147483648 - 1);
const hz = n => 440*pow(2,(n-69)/12);
function start(length) { samples=new Float32Array(round(rate*length)); }
function add(at, duration, voice) {
    const offset=round(rate*at), size=round(duration*rate);
    for(let j=0;j<size;j++) {
        if(samples.length<rate*24 && offset+j>=samples.length) break;
        const envelope=Math.min(1,j/32,(size-j)/Math.min(1600,size*.2));
        samples[(offset+j)%samples.length]+=voice(j/rate)*envelope;
    }
}
// Frequency-dependent partial decay and a short, damped pick transient.
function string(at,n,gain,hold=1.6) {
    let prev=0;
    const w=tau*hz(n), phase=noise()*.1, p=.22+noise()*.055;
    for(let i=1;i<=7;i++) {
        const a=gain*sin(Math.PI*i*p)/pow(i,1.38);
        const f=w*i*(1+.000062*i*i), k=(2.9+i*.56)/hold;
        add(at,hold*1.4,t=>a*sin(f*t+phase)*(1-exp(-680*t))*exp(-k*t));
    }
    add(at,.06,t=>gain*.095*exp(-105*t)*(prev=.5*prev+.5*noise()));
}
function felt(at,n,gain) {
    const w=hz(n)*tau;
    add(at,3.85,t=>gain*(1-exp(-42*t))*exp(-1.18*t)*
        (.56*sin(w*t)+.44*sin(w*1.0016*t)+.23*sin(w*t*2.003)*exp(-1.5*t)+.08*sin(w*t*3.01)*exp(-4*t)));
}
function mallet(at,n,gain,length=2) {
    const w=hz(n)*tau;
    add(at,length,t=>gain*(1-exp(-380*t))*(sin(w*t)*exp(-4*t/length)
        +.32*sin(3.982*w*t)*exp(-18*t/length)+.13*sin(6.23*w*t)*exp(-46*t/length)));
}
function brush(at,length,gain,swell=false) {
    let a=0,b=0;
    add(at,length,t=>{
        a=.61*a+.39*noise(); b=.88*b+.12*a;
        return gain*(a-b)*(swell?sin(Math.PI*t/length)**2:exp(-6*t/length));
    });
}
function render(name,peak,wet,loop=false) {
    // Periodic reflections include the end of the previous phrase on looping stems.
    const size=samples.length, out=new Float32Array(samples);
    for(const delay of [.043,.079,.113,.164,.227,.332,.418]) {
        let d=round(delay*rate), low=0;
        const level=wet*(.23+.06*noise())/(1+delay*4);
        for(let i=loop?-100:0;i<size;i++) {
            low=.64*low+.36*(samples[i-d]??(loop?samples[i-d+size]:0));
            if(i>=0)out[i]+=level*low;
        }
    }
    let max=0,rms=0;
    for(let i=0;i<size;i++) {
        if(!loop)out[i]*=Math.min(1,(size-i)/1600);
        out[i]=Math.tanh(1.45*out[i]);
        max=Math.max(max,Math.abs(out[i])); rms+=out[i]**2;
    }
    const buf=Buffer.alloc(44+2*size);
    buf.write("RIFF"); buf.writeUInt32LE(buf.length-8,4);buf.write("WAVEfmt ",8);
    buf.writeUInt32LE(16,16);buf.writeUInt16LE(1,20);buf.writeUInt16LE(1,22);
    buf.writeUInt32LE(rate,24);buf.writeUInt32LE(rate*2,28);buf.writeUInt16LE(2,32);
    buf.writeUInt16LE(16,34);buf.write("data",36);buf.writeUInt32LE(size*2,40);
    for(let i=0;i<size;i++)buf.writeInt16LE(round(32767*peak*out[i]/max),44+i*2);
    fs.writeFileSync(path.join(__dirname,"../Assets/Celestial/Resources/Audio",name+".wav"),buf);
    console.log(name,size/rate,"s, RMS dB",round(20*Math.log10(peak*Math.sqrt(rms/size)/max)), "join",buf.readInt16LE(44)-buf.readInt16LE(buf.length-2));
}

start(72);
// Dmaj9 – F#m – G6 – A6, with a B minor bridge and a suspended turnaround.
const chords=[
    [38,54,57,61,64],[42,52,57,61,66],[43,54,59,62,64],[45,55,59,62,64],
    [35,54,57,62,66],[40,55,59,62,66],[38,54,57,59,64],[45,55,61,64,69],
    [43,54,57,59,62],[42,52,57,61,64],[40,55,59,62,66],[45,54,59,61,64]
];
const form=[0,1,2,3,4,5,2,7, 4,1,8,9,5,8,10,3, 0,1,2,11,4,5,6,3];
const melody=[
    [0,69,1.5,73,2,76,4,78],[1,76,3,73],[0,71,2,69,3.5,66],[2,64,4,69,5,71],
    [0,73,3,74,4,78],[.5,79,2,78,3,76,5,71],[0,74,4,71],[0,69],
    [1,66,2,69,3,71,5,74],[0,73,4,69],[0,66,2,67,4,71],[.5,69],
    [0,64,3,66,4,67],[0,71,2,74,4,78],[0,76,3,71],[2,69,4,73,5,76],
    [0,78,2,81,4,76],[1,73,3,69,5,66],[0,67,2,71,3,74],[0,73,4,69,5,71],
    [0,74,3,78,4,76],[0,71,2,69,4,67],[0,66,3,64],[1,62,4,64]
];
form.forEach((id,i)=>{
    const time=i*3, c=chords[id], phrase=melody[i];
    string(time,c[0],.44,2.9);
    if(i%4!==3) string(time+1.51,c[0]+12,.20,1.35);
    c.slice(1).forEach((n,j)=>felt(time+.025*j,n,.085));
    const pattern=i%2?[2,3,1,4,3,2]:[1,2,4,3,2,3];
    pattern.forEach((k,j)=>{
        if((i%4===3&&j>=4)||(i<4&&j===0))return;
        string(time+.5*j+.014+noise()*.011,c[k],(.14+noise()*.021)*(j===3?1.2:1),1.36);
    });
    for(let j=0;j<phrase.length;j+=2){
        const t=time+.5*phrase[j]+.009, n=phrase[j+1], amp=(j===0?.205:.155)+noise()*.017;
        if(i>=8&&i<16)string(t,n,amp*1.6,1.85);
        else mallet(t,n,amp,2.15);
        felt(t+.014,n-12,.083);
    }
    if(i>=4&&i<22){
        brush(time+1.48,.36,.083);
        brush(time+.745,.13,.044);
        if(i%2)brush(time+2.48,.34,.062,true);
    }
});
render("Drift",.81,.84,true);

// A quiet shoreline. Crossfade independent ends of the filtered wash.
start(24);
let low=0,mid=0,high=0;
const tail=rate*2;
for(let i=0;i<samples.length+tail;i++){
    const t=i/rate,x=noise();
    low=.982*low+.018*x; mid=.91*mid+.09*x; high=.66*high+.34*x;
    const tide=.55+.21*sin(t*tau/8)+.17*cos(t*tau/6);
    const sea=(low+.28*mid)*tide+.10*(high-mid)*tide*tide;
    samples[i%samples.length]+=sea*Math.min(1,i/tail,(samples.length+tail-i)/tail);
}
render("Halo",.31,.32,true);

// Wooden key, seed, double knock, silk glide, folded fan, ceramic answer, cadence, sky opening.
start(.24);mallet(0,69,.52,.093);string(.008,57,.28,.13);brush(0,.04,.23);render("Button",.58,.17);
start(.19);mallet(0,81,.24,.086);brush(0,.065,.29);render("Selection",.36,.1);
start(.44);for(const t0 of [0,.093]){add(t0,.23,t=>.65*sin(tau*(152*t+.88*(1-exp(-65*t))))*exp(-25*t));brush(t0,.09,.37);}
render("Blocked",.65,.14);
start(.71);brush(0,.14,.39,true);string(.012,74,.42,.38);mallet(.064,81,.15,.46);render("Release",.59,.43);
start(.86);brush(.006,.24,.27,true);[62,69,76,81].forEach((n,i)=>string(i*.049,n,.34,.47));render("Transform",.61,.48);
start(1.16);mallet(0,76,.29,.55);mallet(.163,78,.33,.83);felt(.16,66,.12);render("Hint",.57,.46);
start(2.54);[50,57,62,66,69,76,74].forEach((n,i)=>string([0,.03,.065,.13,.22,.36,.59][i],n,.27,1.34));
mallet(.59,86,.11,1.6);felt(.59,62,.19);render("Complete",.72,.69);
start(3.14);brush(0,.42,.22,true);[55,62,66,71,74,78,81,86].forEach((n,i)=>mallet(.026+i*.094,n,.22,1.69));
[50,57,66,76].forEach((n,i)=>felt(.7+i*.04,n,.16));render("Unlock",.71,.79);
