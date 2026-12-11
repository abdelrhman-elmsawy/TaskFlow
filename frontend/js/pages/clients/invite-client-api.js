(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const form = document.querySelector("#inviteClientForm");
  const id = new URLSearchParams(location.search).get("id");
  const esc = (value) => String(value ?? "—").replace(/[&<>"']/g, (char) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);
  const back = () => id ? "details.html?id=" + encodeURIComponent(id) : "index.html";

  async function init() {
    const baseUrl = document.querySelector('meta[name="taskflow-api-base-url"]')?.content?.trim()
      || window.TASKFLOW_API_BASE_URL;
    const identity = window.TaskFlowIdentity;
    const workspace = window.TaskFlowWorkspace;
    if (baseUrl && typeof identity?.getAccessToken === "function" &&
        typeof workspace?.getActiveWorkspaceId === "function") {
      api.configure({
        baseUrl,
        getAccessToken: () => identity.getAccessToken(),
        getWorkspaceId: () => workspace.getActiveWorkspaceId()
      });
    } else {
      form.innerHTML = '<section class="detail-card"><h2>Sign-in integration is not configured</h2><p class="api-state error">The application must connect the real Identity session and active Workspace before sending invitations.</p><a class="button secondary" href="index.html">Back to Clients</a></section>';
      return;
    }
    if (!id) {
      form.innerHTML = '<section class="detail-card"><h2>Client ID is missing</h2><a class="button secondary" href="index.html">Back to Clients</a></section>';
      return;
    }
    form.innerHTML = '<section class="detail-card"><p>Loading client from TaskFlow…</p></section>';
    try {
      const [client, projects, existingGrants, linkedUsers] = await Promise.all([
        api.clients.get(id), api.projects.list(), api.clients.projectAccess.list(id), api.clients.users.list(id)
      ]);
      form.innerHTML = `
        <section class="detail-card">
          <h2>Client</h2>
          <p><strong>${esc(client.name)}</strong></p>
          <p>${esc(client.company)}</p>
          <p>${esc(client.email)}</p>
        </section>
        <section class="detail-card">
          <h2>Send a secure client invitation</h2>
          <p>The invitation is single-use, expires after seven days, and can only be accepted by an account with the same verified email address.</p>
          <label class="form-field">
            <span>Recipient email</span>
            <input id="clientInvitationEmail" name="email" type="email" maxlength="254"
              autocomplete="email" value="${esc(client.email)}" required>
          </label>
          <h3>Linked portal accounts</h3>
          <div id="linkedClientUsers">
            ${linkedUsers.length ? linkedUsers.map(user => `
              <div class="form-field" data-client-user="${esc(user.userId)}">
                <span><strong>${esc(user.displayName || user.email)}</strong> — ${esc(user.email)}
                  <small>${user.isActive ? "Active" : "Revoked"} · linked ${esc(new Date(user.linkedAtUtc).toLocaleDateString())}</small>
                </span>
                ${user.isActive ? `<button class="button secondary" type="button" data-revoke-client-user="${esc(user.userId)}">Revoke Portal Access</button>` : ""}
              </div>`).join("") : '<p class="muted">No client accounts have accepted an invitation yet.</p>'}
          </div>
          <h3>Projects this client can access</h3>
          <p>Select only the projects this client is authorized to see. Access is enforced again by the server on every portal request.</p>
          <div id="clientProjectAccessOptions">
            ${projects.length ? projects.map(project => {
              const active = existingGrants.some(grant => grant.projectId === project.id && grant.isActive);
              return `<label class="form-field"><span><input type="checkbox" name="projectIds" value="${esc(project.id)}" ${active ? "checked" : ""}> ${esc(project.name)}</span></label>`;
            }).join("") : '<p class="muted">No active projects are available in this workspace.</p>'}
          </div>
          <p id="invitationStatus" class="api-state" role="status" aria-live="polite"></p>
          <div class="form-actions">
            <a class="button secondary" href="${back()}">Back to Client</a>
            <button class="button primary" id="sendClientInvitation" type="submit">Send Invitation</button>
          </div>
        </section>`;
      form.addEventListener("click", async (event) => {
        const revokeButton = event.target.closest("[data-revoke-client-user]");
        if (!revokeButton) return;
        const userId = revokeButton.dataset.revokeClientUser;
        if (!window.confirm("Revoke this client's portal access?")) return;
        revokeButton.disabled = true;
        try {
          await api.clients.users.revoke(id, userId);
          revokeButton.closest("[data-client-user]")?.remove();
          const status = form.querySelector("#invitationStatus");
          status.className = "api-state success";
          status.textContent = "Client portal access revoked.";
        } catch (error) {
          revokeButton.disabled = false;
          const status = form.querySelector("#invitationStatus");
          status.className = "api-state error";
          status.textContent = error.message || "Portal access could not be revoked.";
        }
      });
      form.addEventListener("submit", async (event) => {
        event.preventDefault();
        const email = form.elements.email.value.trim();
        const button = form.querySelector("#sendClientInvitation");
        const status = form.querySelector("#invitationStatus");
        if (!form.elements.email.checkValidity()) {
          form.elements.email.reportValidity();
          return;
        }
        button.disabled = true;
        status.className = "api-state";
        status.textContent = "Saving project access and sending invitation…";
        try {
          const selected = new Set(Array.from(form.querySelectorAll('input[name="projectIds"]:checked'))
            .map(input => input.value));
          for (const project of projects) {
            const grant = existingGrants.find(item => item.projectId === project.id);
            if (selected.has(project.id) && !grant?.isActive) {
              await api.clients.projectAccess.grant(id, project.id);
            } else if (!selected.has(project.id) && grant?.isActive) {
              await api.clients.projectAccess.revoke(id, project.id);
            }
          }
          const invitation = await api.clients.invitations.create(id, email);
          status.className = "api-state success";
          status.textContent = "Invitation email sent to " + invitation.email +
            ". " + selected.size + " project(s) shared. It expires on " +
            new Date(invitation.expiresAtUtc).toLocaleString() + ".";
          button.textContent = "Invitation Sent";
        } catch (error) {
          status.className = "api-state error";
          status.textContent = error.message || "The invitation could not be sent.";
          button.disabled = false;
        }
      });
    } catch (error) {
      form.innerHTML = `<section class="detail-card"><h2>Client could not be loaded</h2><p class="api-state error">${esc(error.message || "The server could not load this client.")}</p><a class="button secondary" href="index.html">Back to Clients</a></section>`;
    }
    if (window.lucide) window.lucide.createIcons({ attrs: { "aria-hidden": "true" } });
  }
  init();
})();
