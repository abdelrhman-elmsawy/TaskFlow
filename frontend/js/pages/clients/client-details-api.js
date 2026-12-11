(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const container = document.querySelector("#clientDetails");
  const id = new URLSearchParams(location.search).get("id");
  const escapeHtml = (value) => String(value ?? "—").replace(/[&<>"']/g, (char) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);
  const formatDate = (value) => {
    if (!value) return "—";
    const parsed = new Date(value);
    return Number.isNaN(parsed.getTime()) ? "—" :
      new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeStyle: "short" }).format(parsed);
  };
  const toast = (message) => {
    const region = document.querySelector("#toastRegion");
    if (!region) return;
    const element = document.createElement("div");
    element.className = "toast";
    element.textContent = message;
    region.append(element);
    window.setTimeout(() => element.remove(), 3500);
  };

  let client = null;
  let contacts = [];
  let activity = { items: [], totalCount: 0 };
  let activityPage = 1;
  const activityPageSize = 10;
  let contactEditorId = null;

  function renderContacts() {
    const host = container.querySelector("#clientContacts");
    if (!host) return;
    const rows = contacts.length ? contacts.map((contact) => `
      <article class="contact-management-row">
        <div class="contact-management-copy">
          <strong>${escapeHtml(contact.name)}</strong>
          <span>${escapeHtml(contact.email)}</span>
          <span>${escapeHtml(contact.phone || "No phone")} · ${escapeHtml(contact.jobTitle || "No role")}</span>
          ${contact.isPrimary ? '<span class="status active">Primary contact</span>' : ""}
        </div>
        <div class="contact-management-actions">
          <button class="button secondary" type="button" data-edit-contact="${escapeHtml(contact.id)}">Edit</button>
          <button class="button secondary" type="button" data-delete-contact="${escapeHtml(contact.id)}">Delete</button>
        </div>
      </article>`).join("") : "<p>No additional contacts have been added.</p>";
    host.innerHTML = rows;
    const count = container.querySelector("#contactCount");
    if (count) count.textContent = String(contacts.length);
  }

  function renderEditor(contact = null) {
    contactEditorId = contact?.id || null;
    const host = container.querySelector("#contactEditor");
    host.hidden = false;
    host.innerHTML = `
      <form id="clientContactForm" class="contact-editor-form">
        <h3>${contact ? "Edit contact" : "Add contact"}</h3>
        <div class="drawer-grid">
          <label class="form-field"><span>Full name *</span><input name="name" required maxlength="160" value="${escapeHtml(contact?.name || "")}"></label>
          <label class="form-field"><span>Email address *</span><input name="email" type="email" required maxlength="254" value="${escapeHtml(contact?.email || "")}"></label>
          <label class="form-field"><span>Phone</span><input name="phone" type="tel" maxlength="40" value="${escapeHtml(contact?.phone || "")}"></label>
          <label class="form-field"><span>Job title</span><input name="jobTitle" maxlength="120" value="${escapeHtml(contact?.jobTitle || "")}"></label>
          <label class="checkbox-row"><input name="isPrimary" type="checkbox" ${contact?.isPrimary ? "checked" : ""}><span>Primary contact</span></label>
        </div>
        <div class="contact-editor-actions">
          <button class="button secondary" type="button" data-cancel-contact-editor>Cancel</button>
          <button class="button primary" type="submit">${contact ? "Save contact" : "Add contact"}</button>
        </div>
      </form>`;
    host.querySelector('input[name="name"]').focus();
  }

  function closeEditor() {
    contactEditorId = null;
    const host = container.querySelector("#contactEditor");
    if (host) { host.hidden = true; host.replaceChildren(); }
  }

  function renderPage() {
    container.innerHTML = `
      <header class="details-heading"><h1>Client Details</h1><p>Live client information from the TaskFlow database.</p></header>
      <section class="client-profile-strip">
        <span class="profile-avatar-large">${escapeHtml(client.name.trim().split(/\s+/).slice(0, 2).map((part) => part[0]).join("").toUpperCase())}</span>
        <div class="client-profile-copy"><h2>${escapeHtml(client.name)}</h2><span>${escapeHtml(client.company)}</span></div>
        <span class="status ${escapeHtml(client.status)}">${escapeHtml(client.status)}</span>
        <div class="profile-strip-actions">
          <a class="button secondary" href="edit.html?id=${encodeURIComponent(client.id)}">Edit Client</a>
          <a class="button secondary" href="invite.html?id=${encodeURIComponent(client.id)}">Invite / Project Access</a>
          <a class="button primary" href="deliverables.html?id=${encodeURIComponent(client.id)}">Manage Deliverables</a>
        </div>
      </section>
      <div class="details-layout">
        <div class="details-left">
          <section class="detail-card contact-card"><h2>Client Information</h2><dl>
            <div class="detail-row"><dt>Company</dt><dd>${escapeHtml(client.company)}</dd></div>
            <div class="detail-row"><dt>Email</dt><dd>${escapeHtml(client.email)}</dd></div>
            <div class="detail-row"><dt>Phone</dt><dd>${escapeHtml(client.phone)}</dd></div>
            <div class="detail-row"><dt>Job Title</dt><dd>${escapeHtml(client.jobTitle)}</dd></div>
            <div class="detail-row"><dt>Relationship</dt><dd>${escapeHtml(client.relationship)}</dd></div>
            <div class="detail-row"><dt>Created</dt><dd>${formatDate(client.createdAtUtc)}</dd></div>
          </dl></section>
          <section class="detail-card notes-card"><h2>Notes (internal)</h2><p>${escapeHtml(client.notes)}</p></section>
        </div>
        <div class="details-right">
          <section class="detail-card">
            <div class="section-heading-row"><h2>Contacts (<span id="contactCount">${contacts.length}</span>)</h2><button class="button primary" type="button" id="addContactButton">Add Contact</button></div>
            <div id="clientContacts"></div><div id="contactEditor" hidden></div>
          </section>
          <section class="detail-card"><h2>Project Access</h2><p>Choose which active workspace projects this client can access. The invitation workflow applies explicit project grants.</p><a class="button secondary" href="invite.html?id=${encodeURIComponent(client.id)}">Manage Project Access</a></section>
          <section class="detail-card"><h2>Client Portal</h2><p>Invite a verified client account and manage the projects shared with it.</p><a class="button secondary" href="invite.html?id=${encodeURIComponent(client.id)}">Send Invitation</a></section>
          <section class="detail-card"><h2>Deliverables</h2><p>Create deliverables, upload versions, publish files and manage client change requests.</p><a class="button primary" href="deliverables.html?id=${encodeURIComponent(client.id)}">Open Deliverables</a></section>
        </div>
        <section class="detail-card recent-activity"><div class="section-heading-row"><h2>Client Activity (${activity.totalCount ?? activity.items?.length ?? 0})</h2><span id="activityPageLabel"></span></div>
          <div id="clientActivityItems">${activity.items?.length ? `<ol>${activity.items.map((item) => `<li><strong>${escapeHtml(item.action)}</strong><span>${formatDate(item.occurredAtUtc)}</span></li>`).join("")}</ol>` : "<p>No activity has been recorded for this client.</p>"}</div>
          <div class="contact-editor-actions"><button class="button secondary" type="button" id="previousActivityPage" ${activityPage <= 1 ? "disabled" : ""}>Previous</button><button class="button secondary" type="button" id="nextActivityPage" ${activityPage * activityPageSize >= (activity.totalCount || 0) ? "disabled" : ""}>Next</button></div>
        </section>
      </div>`;
    renderContacts();
  }

  async function reloadContacts() {
    contacts = await api.clients.contacts.list(id);
    renderContacts();
  }

  async function loadActivity() {
    const host = container.querySelector("#clientActivityItems");
    const label = container.querySelector("#activityPageLabel");
    const previous = container.querySelector("#previousActivityPage");
    const next = container.querySelector("#nextActivityPage");
    if (!host || !label || !previous || !next) return;
    host.textContent = "Loading activity…";
    previous.disabled = true;
    next.disabled = true;
    try {
      activity = await api.clients.activity(id, { page: activityPage, pageSize: activityPageSize });
      host.innerHTML = activity.items?.length
        ? `<ol>${activity.items.map((item) => `<li><strong>${escapeHtml(item.action)}</strong><span>${formatDate(item.occurredAtUtc)}</span></li>`).join("")}</ol>`
        : "<p>No activity has been recorded for this client.</p>";
      const pages = Math.max(1, Math.ceil((activity.totalCount || 0) / activityPageSize));
      label.textContent = `Page ${activityPage} of ${pages}`;
      previous.disabled = activityPage <= 1;
      next.disabled = activityPage >= pages;
    } catch (error) {
      host.textContent = error.message || "Unable to load client activity.";
      label.textContent = "Unavailable";
    }
  }

  container.addEventListener("click", async (event) => {
    const add = event.target.closest("#addContactButton");
    const edit = event.target.closest("[data-edit-contact]");
    const remove = event.target.closest("[data-delete-contact]");
    const cancel = event.target.closest("[data-cancel-contact-editor]");
    const previousActivity = event.target.closest("#previousActivityPage");
    const nextActivity = event.target.closest("#nextActivityPage");
    if (previousActivity && activityPage > 1) { activityPage -= 1; await loadActivity(); }
    if (nextActivity && activityPage * activityPageSize < (activity.totalCount || 0)) { activityPage += 1; await loadActivity(); }
    if (add) renderEditor();
    if (edit) {
      const selected = contacts.find((contact) => contact.id === edit.dataset.editContact);
      if (selected) renderEditor(selected);
    }
    if (cancel) closeEditor();
    if (remove) {
      const contactId = remove.dataset.deleteContact;
      const selected = contacts.find((contact) => contact.id === contactId);
      if (!selected || !window.confirm(`Delete contact "${selected.name}"?`)) return;
      remove.disabled = true;
      try {
        await api.clients.contacts.remove(id, contactId);
        await reloadContacts();
        toast("Contact deleted.");
      } catch (error) {
        toast(error.message || "The contact could not be deleted.");
        remove.disabled = false;
      }
    }
  });

  container.addEventListener("submit", async (event) => {
    if (event.target.id !== "clientContactForm") return;
    event.preventDefault();
    const form = event.target;
    const data = new FormData(form);
    const payload = {
      name: String(data.get("name") || "").trim(),
      email: String(data.get("email") || "").trim(),
      phone: String(data.get("phone") || "").trim() || null,
      jobTitle: String(data.get("jobTitle") || "").trim() || null,
      isPrimary: data.get("isPrimary") === "on"
    };
    if (!payload.name || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(payload.email)) {
      toast("Enter a contact name and a valid email address.");
      return;
    }
    const button = form.querySelector('button[type="submit"]');
    button.disabled = true;
    try {
      const isEdit = Boolean(contactEditorId);
      if (isEdit) await api.clients.contacts.update(id, contactEditorId, payload);
      else await api.clients.contacts.create(id, payload);
      await reloadContacts();
      closeEditor();
      toast(isEdit ? "Contact updated." : "Contact added.");
    } catch (error) {
      toast(error.message || "The contact could not be saved.");
      button.disabled = false;
    }
  });

  async function init() {
    if (!id) { container.innerHTML = "<h1>Client ID is missing.</h1>"; return; }
    container.innerHTML = "<p>Loading client from TaskFlow…</p>";
    try {
      [client, contacts] = await Promise.all([
        api.clients.get(id),
        api.clients.contacts.list(id)
      ]);
      renderPage();
      // Activity is independent: its endpoint can fail without blocking client details.
      await loadActivity();
    } catch (error) {
      container.innerHTML = `<section class="detail-card"><h1>Client details unavailable</h1><p class="api-state error">${escapeHtml(error.message || "The server could not load this client.")}</p><a class="button secondary" href="index.html">Back to Clients</a></section>`;
    }
  }
  init();
})();
