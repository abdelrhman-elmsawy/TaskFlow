(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const form = document.querySelector("#inviteClientForm");
  const id = new URLSearchParams(location.search).get("id");
  const esc = (value) => String(value ?? "—").replace(/[&<>"']/g, (char) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);
  const back = () => id ? "details.html?id=" + encodeURIComponent(id) : "index.html";

  async function init() {
    if (!id) {
      form.innerHTML = '<section class="detail-card"><h2>Client ID is missing</h2><a class="button secondary" href="index.html">Back to Clients</a></section>';
      return;
    }
    form.innerHTML = '<section class="detail-card"><p>Loading client from TaskFlow…</p></section>';
    try {
      const client = await api.clients.get(id);
      form.innerHTML = `
        <section class="detail-card">
          <h2>Client</h2>
          <p><strong>${esc(client.name)}</strong></p>
          <p>${esc(client.company)}</p>
          <p>${esc(client.email)}</p>
        </section>
        <section class="detail-card" role="status" aria-live="polite">
          <h2>Client invitations are not connected yet</h2>
          <p>This page does not send invitations or grant project access. The backend invitation endpoint, identity mapping, email delivery, and approved project-access contract must be integrated before this action can be performed.</p>
          <p>No invitation has been created or sent.</p>
          <a class="button secondary" href="${back()}">Back to Client</a>
        </section>`;
    } catch (error) {
      form.innerHTML = `<section class="detail-card"><h2>Client could not be loaded</h2><p class="api-state error">${esc(error.message || "The server could not load this client.")}</p><a class="button secondary" href="index.html">Back to Clients</a></section>`;
    }
    if (window.lucide) window.lucide.createIcons({ attrs: { "aria-hidden": "true" } });
  }
  init();
})();
