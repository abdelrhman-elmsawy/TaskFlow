(function(){
"use strict";
const api=window.TaskFlowClientsApi,container=document.querySelector("#clientDetails"),id=new URLSearchParams(location.search).get("id");
const esc=v=>String(v??"—").replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
const date=v=>{if(!v)return"—";const d=new Date(v);return Number.isNaN(d.getTime())?"—":new Intl.DateTimeFormat(undefined,{dateStyle:"medium",timeStyle:"short"}).format(d);};
async function init(){
if(!id){container.innerHTML="<h1>Client ID is missing.</h1>";return;}
container.innerHTML="<p>Loading client from TaskFlow…</p>";
try{
const [c,contacts,activity]=await Promise.all([api.clients.get(id),api.clients.contacts.list(id),api.clients.activity(id)]);
container.innerHTML=`<header class="details-heading"><h1>Client Details</h1><p>Live client information from the TaskFlow database.</p></header>
<section class="client-profile-strip"><span class="profile-avatar-large">${esc(c.name.split(/\s+/).slice(0,2).map(x=>x[0]).join("").toUpperCase())}</span><div class="client-profile-copy"><h2>${esc(c.name)}</h2><span>${esc(c.company)}</span></div><span class="status ${esc(c.status)}">${esc(c.status)}</span><div class="profile-strip-actions"><a class="button secondary" href="edit.html?id=${encodeURIComponent(c.id)}">Edit Client</a></div></section>
<div class="details-layout"><div class="details-left"><section class="detail-card contact-card"><h2>Client Information</h2><dl><div class="detail-row"><dt>Company</dt><dd>${esc(c.company)}</dd></div><div class="detail-row"><dt>Email</dt><dd>${esc(c.email)}</dd></div><div class="detail-row"><dt>Phone</dt><dd>${esc(c.phone)}</dd></div><div class="detail-row"><dt>Job Title</dt><dd>${esc(c.jobTitle)}</dd></div><div class="detail-row"><dt>Relationship</dt><dd>${esc(c.relationship)}</dd></div><div class="detail-row"><dt>Created</dt><dd>${date(c.createdAtUtc)}</dd></div></dl></section><section class="detail-card notes-card"><h2>Notes (internal)</h2><p>${esc(c.notes)}</p></section></div>
<div class="details-right"><section class="detail-card"><h2>Contacts (${contacts.length})</h2>${contacts.length?contacts.map(x=>`<p><strong>${esc(x.name)}</strong> · ${esc(x.email)} · ${esc(x.phone)} ${x.isPrimary?"· Primary":""}</p>`).join(""):"<p>No additional contacts have been added.</p>"}</section><section class="detail-card"><h2>Linked Projects</h2><p>Project linking is unavailable until the Projects ownership and client-link API is integrated.</p></section><section class="detail-card"><h2>Portal Access</h2><p>Portal invitations are unavailable until the Identity and invitation delivery integrations are connected.</p></section></div>
<section class="detail-card recent-activity"><h2>Client Activity (${activity.totalCount??activity.items?.length??0})</h2>${activity.items?.length?`<ol>${activity.items.map(x=>`<li><strong>${esc(x.action)}</strong><span>${date(x.occurredAtUtc)}</span></li>`).join("")}</ol>`:"<p>No activity has been recorded for this client.</p>"}</section></div>`;
if(window.lucide)window.lucide.createIcons({attrs:{"aria-hidden":"true"}});
}catch(e){container.innerHTML=`<section class="detail-card"><h1>Client details unavailable</h1><p class="api-state error">${esc(e.message||"The server could not load this client.")}</p><a class="button secondary" href="index.html">Back to Clients</a></section>`;}
}
init();
})();
