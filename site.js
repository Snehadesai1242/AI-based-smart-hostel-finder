const io=new IntersectionObserver(e=>e.forEach(x=>{if(x.isIntersecting){x.target.classList.add('in');io.unobserve(x.target)}}),{threshold:.1});
document.querySelectorAll('.reveal').forEach((el,i)=>{el.style.transitionDelay=(i%6)*70+'ms';io.observe(el)});
setTimeout(()=>document.querySelectorAll('.toast').forEach(t=>t.remove()),5000);
const tok=document.querySelector('input[name=__RequestVerificationToken]')?.value;
document.querySelectorAll('form').forEach(f=>{ if((f.method||'').toLowerCase()==='post'&&!f.querySelector('input[name=__RequestVerificationToken]')&&tok){const i=document.createElement('input');i.type='hidden';i.name='__RequestVerificationToken';i.value=tok;f.appendChild(i);}
 if(f.dataset.confirm)f.addEventListener('submit',e=>{if(!confirm(f.dataset.confirm))e.preventDefault();}); });
document.querySelectorAll('[data-toggle]').forEach(b=>b.addEventListener('click',()=>document.querySelector(b.dataset.toggle).classList.toggle('open')));
document.querySelectorAll('[data-print]').forEach(b=>b.addEventListener('click',()=>window.print()));
const ph="data:image/svg+xml,"+encodeURIComponent("<svg xmlns='http://www.w3.org/2000/svg' width='600' height='400'><defs><linearGradient id='g'><stop offset='0' stop-color='#c7d2fe'/><stop offset='1' stop-color='#a5f3fc'/></linearGradient></defs><rect fill='url(#g)' width='100%' height='100%'/><text x='50%' y='50%' text-anchor='middle' font-size='42'>🏠</text></svg>");
document.addEventListener('error',e=>{if(e.target.tagName==='IMG'&&!e.target.dataset.f){e.target.dataset.f=1;e.target.src=ph;}},true);
document.querySelectorAll('img[src=""]').forEach(i=>i.src=ph);
document.querySelectorAll('.thumbs img').forEach(t=>t.addEventListener('click',()=>{const b=document.getElementById('bigimg');if(b)b.src=t.src;}));
const mo=document.getElementById('months');if(mo)mo.addEventListener('change',()=>{document.getElementById('tot').textContent='₹'+(+mo.dataset.price*+mo.value).toLocaleString('en-IN');});
document.querySelectorAll('.pay-btn').forEach(b=>b.addEventListener('click',async()=>{
 const H={'Content-Type':'application/json','RequestVerificationToken':tok};b.disabled=true;
 try{const r=await fetch('/Payment/Create/'+b.dataset.id,{method:'POST',headers:H});if(!r.ok)throw 0;const o=await r.json();
  const done=async(pid,sig)=>{const v=await fetch('/Payment/Verify',{method:'POST',headers:H,body:JSON.stringify({bookingId:+b.dataset.id,orderId:o.orderId,paymentId:pid,signature:sig||''})});location.href=v.ok?'/Payment/Receipt/'+b.dataset.id:'/Dashboard';};
  if(o.demo){if(confirm('DEMO MODE (no Razorpay keys configured).\nSimulate a successful payment of ₹'+(o.amount/100).toLocaleString('en-IN')+'?'))await done('demo_pay_'+Date.now());else b.disabled=false;return;}
  new Razorpay({key:o.key,amount:o.amount,currency:'INR',name:'HostelFinder Pro',description:o.desc,order_id:o.orderId,prefill:{name:o.name,email:o.email,contact:o.phone},theme:{color:'#4f46e5'},handler:x=>done(x.razorpay_payment_id,x.razorpay_signature),modal:{ondismiss:()=>b.disabled=false}}).open();
 }catch{b.disabled=false;alert('Could not start payment. Please try again.');}}));
