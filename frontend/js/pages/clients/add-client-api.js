(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const form = document.querySelector("#createClientForm");
  const toast = (message) => { const region=document.querySelector("#toastRegion"); const el=document.createElement("div"); el.className="toast"; el.textContent=message; region.append(el); setTimeout(()=>el.remove(),3500); };
  const escapeHtml = (v) => String(v ?? "").replace(/[&<>"']/g, c => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
  form.innerHTML = `
    <section class="drawer-section"><h2><i data-lucide="user-round"></i>Contact Information</h2><div class="drawer-grid">
      ${field("Full Name","name","text",true)}${field("Job Title or Role","jobTitle","text")}
      ${field("Email Address","email","email",true)}${field("Phone Number","phone","tel")}
    </div></section>
    <section class="drawer-section"><h2><i data-lucide="building-2"></i>Business Information</h2><div class="drawer-grid">
      <div class="field-span">${field("Company / Business Name","company","text",true)}</div>
      <div class="field-span"><label class="form-field"><span>Notes (optional)</span><textarea name="notes" rows="3" maxlength="4000"></textarea></label></div>
      <label class="form-field"><span>Relationship</span><select name="relationship"><option value="corporate">Corporate</option><option value="individual">Individual</option></select></label>
    </div></section>
    <p class="demo-note"><i data-lucide="info"></i><span>Project linking and portal invitations will become available when their real backend integrations are connected. No invitation will be sent by saving this client.</span></p>
    <footer class="drawer-footer"><a class="button secondary" href="index.html">Cancel</a><button class="button primary" type="submit"><i data-lucide="plus"></i><span>Save Client</span></button></footer>`;
  function field(label,name,type,required=false) { return `<label class="form-field"><span>${label}${required?" <b>*</b>":" <em>(optional)</em>"}</span><span class="input-with-icon"><i data-lucide="${name==="email"?"mail":name==="phone"?"phone":name==="company"?"building":"user-round"}"></i><input name="${name}" type="${type}" ${required?"required":""} ${name==="email"?'maxlength="254"':""}></span><small class="field-error"></small></label>`; }
  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    const data=new FormData(form);
    const payload={name:String(data.get("name")||"").trim(),company:String(data.get("company")||"").trim(),email:String(data.get("email")||"").trim(),phone:String(data.get("phone")||"").trim()||null,jobTitle:String(data.get("jobTitle")||"").trim()||null,notes:String(data.get("notes")||"").trim()||null,relationship:data.get("relationship")};
    if(!payload.name||!payload.company||!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(payload.email)){toast("Enter a name, company and valid email address.");return;}
    const button=form.querySelector('button[type="submit"]'); button.disabled=true;
    try { const client=await api.clients.create(payload); toast("Client saved to the TaskFlow database."); window.location.href="details.html?id="+encodeURIComponent(client.id); }
    catch(error){toast(error.message||"The server could not save this client.");}
    finally{button.disabled=false;}
  });
  if(window.lucide)window.lucide.createIcons({attrs:{"aria-hidden":"true"}});
  const toggle=document.querySelector("#menuToggle"),sidebar=document.querySelector("#primarySidebar"),overlay=document.querySelector("#sidebarOverlay");
  toggle.addEventListener("click",()=>{const open=sidebar.classList.toggle("open");overlay.classList.toggle("open",open);toggle.setAttribute("aria-expanded",String(open));});
  overlay.addEventListener("click",()=>{sidebar.classList.remove("open");overlay.classList.remove("open");toggle.setAttribute("aria-expanded","false");});
})();
