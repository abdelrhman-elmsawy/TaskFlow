(function () {
  "use strict";
  const api=window.TaskFlowClientsApi, form=document.querySelector("#editClientForm");
  const id=new URLSearchParams(location.search).get("id");
  const toast=(message)=>{const r=document.querySelector("#toastRegion"),e=document.createElement("div");e.className="toast";e.textContent=message;r.append(e);setTimeout(()=>e.remove(),3500);};
  const esc=(v)=>String(v??"").replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
  function field(label,name,value,type="text",required=false){return `<label class="form-field"><span>${label}${required?" <b>*</b>":" <em>(optional)</em>"}</span><span class="input-with-icon"><input name="${name}" type="${type}" value="${esc(value)}" ${required?"required":""}></span></label>`;}
  async function init(){
    if(!id){form.innerHTML="<p>Client ID is missing.</p>";return;}
    form.innerHTML="<p>Loading client from TaskFlow…</p>";
    try{
      const c=await api.clients.get(id);
      form.innerHTML=`<section class="drawer-section"><h2>Contact Information</h2><div class="drawer-grid">${field("Full Name","name",c.name,"text",true)}${field("Job Title or Role","jobTitle",c.jobTitle)}${field("Email Address","email",c.email,"email",true)}${field("Phone Number","phone",c.phone,"tel")}</div></section>
      <section class="drawer-section"><h2>Business Information</h2><div class="drawer-grid"><div class="field-span">${field("Company / Business Name","company",c.company,"text",true)}</div><label class="form-field"><span>Relationship</span><select name="relationship"><option value="corporate" ${c.relationship==="corporate"?"selected":""}>Corporate</option><option value="individual" ${c.relationship==="individual"?"selected":""}>Individual</option></select></label><div class="field-span"><label class="form-field"><span>Notes</span><textarea name="notes" rows="3" maxlength="4000">${esc(c.notes)}</textarea></label></div></div></section>
      <p class="demo-note">Project linking and portal invitations are not connected to the backend yet.</p>
      <footer class="drawer-footer"><button class="button ${c.status==="archived"?"restore":"danger"}" type="button" id="archiveClientButton">${c.status==="archived"?"Restore Client":"Archive Client"}</button><span class="footer-spacer"></span><a class="button secondary" href="details.html?id=${encodeURIComponent(id)}">Cancel</a><button class="button primary" type="submit">Save Changes</button></footer>`;
      $("#archiveClientButton").addEventListener("click",async()=>{if(c.status!=="archived"&&!confirm("Archive this client?"))return;const b=$("#archiveClientButton");b.disabled=true;try{if(c.status==="archived")await api.clients.restore(id);else await api.clients.archive(id);location.href="details.html?id="+encodeURIComponent(id);}catch(e){toast(e.message||"The server could not update this client.");b.disabled=false;}});
    }catch(e){form.innerHTML=`<p class="api-state error">${esc(e.message||"Unable to load client.")}</p><a class="button secondary" href="index.html">Back to Clients</a>`;}
  }
  form.addEventListener("submit",async event=>{event.preventDefault();if(!id)return;const d=new FormData(form),payload={name:String(d.get("name")||"").trim(),company:String(d.get("company")||"").trim(),email:String(d.get("email")||"").trim(),phone:String(d.get("phone")||"").trim()||null,jobTitle:String(d.get("jobTitle")||"").trim()||null,notes:String(d.get("notes")||"").trim()||null,relationship:d.get("relationship")};const b=form.querySelector('button[type="submit"]');b.disabled=true;try{await api.clients.update(id,payload);toast("Client updated in the TaskFlow database.");location.href="details.html?id="+encodeURIComponent(id);}catch(e){toast(e.message||"The server could not update this client.");b.disabled=false;}});
  function $(s){return form.querySelector(s);}
  init();
  if(window.lucide)window.lucide.createIcons({attrs:{"aria-hidden":"true"}});
})();
