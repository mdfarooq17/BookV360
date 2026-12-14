export async function renderAccount(page,{app,me,base,api,esc,money,date,form,field,msg,link}){
if(!me){location.href=base+'login';return}
app.innerHTML=`<div class="account"><aside class="account-nav"><strong>My account</strong>${[['profile','Personal details'],['security','Password & security'],['history','Booking history'],['tickets','My tickets'],['requests','Correction requests']].map(([p,n])=>`<a class="${page===p?'active':''}" href="${base+p}">${n}</a>`).join('')}</aside><section id="account-content"></section></div>`;
const c=document.querySelector('#account-content');
if(page==='profile'){
const p=await api('/api/account/profile');
c.innerHTML=`<h1>Personal details</h1><p>Manage your account information.</p><section class="panel"><form id="profileform"><label>Email<input value="${esc(p.email)}" readonly></label><label>Username<input value="${esc(p.username)}" readonly></label>${field('phone','Phone number','tel',p.phone||'',false)}<button>Save changes</button></form><p id="message" role="status"></p><p>For name or email corrections, ${link('requests','submit a correction request')}.</p></section>`;
form('#profileform',async d=>{await api('/api/account/profile',d);msg('Profile updated.')});
}else if(page==='security'){
c.innerHTML=`<h1>Password & security</h1><section class="panel"><form id="passwordform">${field('currentPassword','Current password','password')}${field('newPassword','New password','password')}${field('confirm','Confirm new password','password')}<button>Change password</button></form><p id="message" role="status"></p></section>`;
form('#passwordform',async d=>{if(d.newPassword!==d.confirm)throw Error('Passwords do not match.');await api('/api/account/password',{currentPassword:d.currentPassword,newPassword:d.newPassword});document.querySelector('#passwordform').reset();msg('Password changed successfully.')});
}else if(page==='history'){
const rows=await api('/api/bookings');
c.innerHTML=`<h1>Booking history</h1><p>Review your bookings and payment status.</p><label>Filter by status<select id="historyfilter"><option value="">All bookings</option>${['Pending','Approved','Rejected'].map(x=>`<option>${x}</option>`).join('')}</select></label><div id="historyrows"></div>`;
const draw=()=>{const v=document.querySelector('#historyfilter').value;document.querySelector('#historyrows').innerHTML=rows.filter(r=>!v||r.status===v).map(r=>`<article class="panel history-item"><span class="pill">${esc(r.status)}</span><h2>${esc(r.title)}</h2><p>${esc(r.venue)} · ${esc(date(r.created))}</p><strong>${money(r.total)}</strong><p>Payment: ${esc(r.payment_status||r.status)} · Reference: ${esc(r.reference)}</p>${link('tickets','View tickets')}</article>`).join('')||'<div class="panel empty">No matching bookings.</div>'};document.querySelector('#historyfilter').onchange=draw;draw();
}else{
const rows=await api('/api/account/requests');
c.innerHTML=`<h1>Correction requests</h1><section class="panel"><form id="correction"><label>Describe the correction<textarea name="message" required maxlength="2000"></textarea></label><button>Submit request</button></form><p id="message" role="status"></p></section><h2>Previous requests</h2>${rows.map(r=>`<article class="panel history-item"><span class="pill">${esc(r.status)}</span><p>${esc(r.message)}</p></article>`).join('')||'<p>No requests yet.</p>'}`;
form('#correction',async d=>{await api('/api/requests',d);await renderAccount(page,{app,me,base,api,esc,money,date,form,field,msg,link});msg('Request submitted.')});
}}
