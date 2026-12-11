(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const root = document.getElementById("deliverablesPage");
  const clientId = new URLSearchParams(location.search).get("id");
  let client;
  let projects = [];
  let deliverables = [];

  const esc = value => String(value ?? "—").replace(/[&<>"']/g, ch =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[ch]);
  const date = value => value ? new Date(value).toLocaleString() : "—";
  const notify = (text, error = false) => {
    const node = document.createElement("div");
    node.className = "toast";
    node.textContent = text;
    if (error) node.classList.add("error");
    document.getElementById("toastRegion")?.append(node);
    window.setTimeout(() => node.remove(), 3500);
  };
  function message(title, detail, error = false) {
    root.innerHTML = `<section class="detail-card"><h1>${esc(title)}</h1><p class="${error ? "deliverable-error" : "deliverable-muted"}">${esc(detail)}</p></section>`;
  }

  async function load() {
    if (!clientId) return message("Client ID is missing", "Return to the Clients list.", true);
    const baseUrl = document.querySelector('meta[name="taskflow-api-base-url"]')?.content?.trim()
      || window.TASKFLOW_API_BASE_URL;
    const identity = window.TaskFlowIdentity;
    const workspace = window.TaskFlowWorkspace;
    if (!baseUrl || typeof identity?.getAccessToken !== "function" ||
        typeof workspace?.getActiveWorkspaceId !== "function") {
      return message("API session is not configured",
        "Connect the real Identity access-token provider, active Workspace provider and API base URL first.", true);
    }
    try {
      api.configure({
        baseUrl,
        getAccessToken: () => identity.getAccessToken(),
        getWorkspaceId: () => workspace.getActiveWorkspaceId()
      });
      [client, projects] = await Promise.all([api.clients.get(clientId), api.projects.list()]);
      await refresh();
    } catch (error) {
      message("Deliverables could not be loaded", error.message || "The API request failed.", true);
    }
  }

  async function refresh() {
    const result = await api.clients.deliverables.list(clientId, { page: 1, pageSize: 100 });
    deliverables = result.items || [];
    render();
  }

  function render() {
    root.innerHTML = `
      <header class="details-heading">
        <h1>Deliverables</h1>
        <p>Manage deliverables for <strong>${esc(client.name)}</strong>. Internal notes are visible only in this workspace.</p>
        <div class="profile-strip-actions">
          <a class="button secondary" href="details.html?id=${encodeURIComponent(clientId)}">Back to Client</a>
          <a class="button secondary" href="invite.html?id=${encodeURIComponent(clientId)}">Manage Client Access</a>
        </div>
      </header>
      <section class="deliverable-form">
        <h2>Create deliverable</h2>
        <form id="createDeliverableForm">
          <div class="deliverable-grid">
            <label class="form-field"><span>Project *</span><select name="projectId" required>
              <option value="">Select a project</option>
              ${projects.map(project => `<option value="${esc(project.id)}">${esc(project.name)}</option>`).join("")}
            </select></label>
            <label class="form-field"><span>Title *</span><input name="title" maxlength="180" required></label>
          </div>
          <label class="form-field"><span>Client-visible description</span><textarea name="description" rows="2" maxlength="4000"></textarea></label>
          <label class="form-field"><span>Internal notes (never shown in Client Portal)</span><textarea name="internalNotes" rows="2" maxlength="4000"></textarea></label>
          <button class="button primary" type="submit" ${projects.length ? "" : "disabled"}>Create Deliverable</button>
          ${projects.length ? "" : '<p class="deliverable-muted">No active projects are available in this workspace.</p>'}
        </form>
      </section>
      <section class="deliverable-list" id="deliverableList">
        ${deliverables.length ? deliverables.map(renderCard).join("") : '<section class="detail-card"><p>No deliverables have been created for this client.</p></section>'}
      </section>`;
  }

  function renderCard(item) {
    return `
      <article class="deliverable-card" data-deliverable="${esc(item.id)}">
        <div class="deliverable-card__header"><h3>${esc(item.title)}</h3><span class="deliverable-status">${esc(item.status)}</span></div>
        <p>${esc(item.description || "No client-visible description.")}</p>
        <details><summary>Internal notes</summary><p>${esc(item.internalNotes || "No internal notes.")}</p></details>
        ${item.status === "draft" ? `
          <details><summary>Edit deliverable details</summary>
            <form data-edit-deliverable-form="${esc(item.id)}">
              <label class="form-field"><span>Title</span><input name="title" maxlength="180" required value="${esc(item.title)}"></label>
              <label class="form-field"><span>Client-visible description</span><textarea name="description" rows="2" maxlength="4000">${esc(item.description || "")}</textarea></label>
              <label class="form-field"><span>Internal notes</span><textarea name="internalNotes" rows="2" maxlength="4000">${esc(item.internalNotes || "")}</textarea></label>
              <button class="button secondary" type="submit">Save Changes</button>
            </form>
          </details>` : ""}
        <div class="deliverable-actions">
          <button class="button secondary" type="button" data-load-versions="${esc(item.id)}">Versions & Files</button>
          ${item.status === "draft" ? `<button class="button secondary" type="button" data-submit-deliverable="${esc(item.id)}">Submit for Review</button>` : ""}
          ${item.status === "submitted" ? `<button class="button primary" type="button" data-publish-deliverable="${esc(item.id)}">Publish to Client</button>` : ""}
          <button class="button secondary" type="button" data-load-requests="${esc(item.id)}">Change Requests</button>
        </div>
        <div class="deliverable-detail-host"></div>
      </article>`;
  }

  async function showVersions(card, deliverableId) {
    const host = card.querySelector(".deliverable-detail-host");
    host.textContent = "Loading versions…";
    const versions = await api.clients.deliverables.versions(deliverableId);
    host.innerHTML = `
      ${["draft", "changes-requested", "rejected"].includes(
        card.querySelector(".deliverable-status")?.textContent?.trim())
        ? `<section class="deliverable-version">
            <h4>Upload a new version</h4>
            <input type="file" data-version-file accept=".pdf,.png,.jpg,.jpeg,.docx,.xlsx,.pptx,.zip,.txt">
            <button class="button primary" type="button" data-upload-version="${esc(deliverableId)}">Upload Version</button>
          </section>`
        : '<p class="deliverable-muted">Version uploads are disabled while this deliverable is submitted or published.</p>'}
      <h4>Version history</h4>
      ${versions.length ? versions.map(version => `
        <div class="deliverable-version">
          <span><strong>v${version.versionNumber}</strong> — ${esc(version.originalFileName)} <span class="deliverable-muted">(${date(version.createdAtUtc)})</span></span>
          <button class="button secondary" type="button" data-download-version="${esc(deliverableId)}" data-version-id="${esc(version.id)}" data-file-name="${esc(version.originalFileName)}">Download</button>
        </div>`).join("") : '<p class="deliverable-muted">No versions uploaded yet.</p>'}`;
  }

  async function showChangeRequests(card, deliverableId) {
    const host = card.querySelector(".deliverable-detail-host");
    host.textContent = "Loading change requests…";
    const requests = await api.clients.deliverables.changeRequests(deliverableId);
    host.innerHTML = requests.length ? requests.map(request => `
      <div class="change-request-row">
        <p>${esc(request.description)}</p>
        <span class="deliverable-status">${esc(request.status)}</span>
        <small>${date(request.createdAtUtc)}</small>
        ${request.status === "open" ? `
          <button class="button secondary" type="button" data-change-status="resolved" data-deliverable-id="${esc(deliverableId)}" data-request-id="${esc(request.id)}">Mark Resolved</button>
          <button class="button secondary" type="button" data-change-status="rejected" data-deliverable-id="${esc(deliverableId)}" data-request-id="${esc(request.id)}">Reject Request</button>` : ""}
      </div>`).join("") : '<p class="deliverable-muted">No change requests have been recorded.</p>';
  }

  root.addEventListener("submit", async event => {
    const form = event.target;
    if (form.id !== "createDeliverableForm" && !form.matches("[data-edit-deliverable-form]")) return;
    event.preventDefault();
    const button = form.querySelector('button[type="submit"]');
    button.disabled = true;
    try {
      if (form.id === "createDeliverableForm") {
        await api.clients.deliverables.create(clientId, {
          projectId: form.elements.projectId.value,
          title: form.elements.title.value.trim(),
          description: form.elements.description.value.trim() || null,
          internalNotes: form.elements.internalNotes.value.trim() || null
        });
        notify("Deliverable created.");
      } else {
        await api.clients.deliverables.update(form.dataset.editDeliverableForm, {
          title: form.elements.title.value.trim(),
          description: form.elements.description.value.trim() || null,
          internalNotes: form.elements.internalNotes.value.trim() || null
        });
        notify("Deliverable details updated.");
      }
      await refresh();
    } catch (error) { notify(error.message || "Could not save deliverable.", true); }
    finally { button.disabled = false; }
  });

  root.addEventListener("click", async event => {
    const button = event.target.closest("button");
    if (!button) return;
    const id = button.dataset.deliverable || button.dataset.loadVersions ||
      button.dataset.loadRequests || button.dataset.submitDeliverable ||
      button.dataset.publishDeliverable || button.dataset.uploadVersion ||
      button.dataset.downloadVersion || button.dataset.changeStatus;
    if (!id) return;
    const card = button.closest("[data-deliverable]");
    try {
      if (button.dataset.loadVersions) await showVersions(card, id);
      else if (button.dataset.loadRequests) await showChangeRequests(card, id);
      else if (button.dataset.submitDeliverable) {
        button.disabled = true;
        await api.clients.deliverables.submit(id);
        notify("Deliverable submitted for client review.");
        await refresh();
      } else if (button.dataset.publishDeliverable) {
        button.disabled = true;
        await api.clients.deliverables.publish(id);
        notify("Deliverable published to the client portal.");
        await refresh();
      } else if (button.dataset.uploadVersion) {
        const file = card.querySelector("[data-version-file]")?.files?.[0];
        if (!file) { notify("Choose a file first.", true); return; }
        if (file.size > 50 * 1024 * 1024) {
          notify("Files must be 50 MB or smaller.", true);
          return;
        }
        button.disabled = true;
        await api.clients.deliverables.uploadVersion(id, file);
        notify("New version uploaded.");
        await refresh();
      } else if (button.dataset.downloadVersion) {
        button.disabled = true;
        const blob = await api.clients.deliverables.downloadVersion(id, button.dataset.versionId);
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = button.dataset.fileName || "deliverable-version";
        document.body.append(link);
        link.click();
        link.remove();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
      } else if (button.dataset.changeStatus) {
        button.disabled = true;
        await api.clients.deliverables.updateChangeRequest(
          button.dataset.deliverableId, button.dataset.requestId, button.dataset.changeStatus);
        notify("Change request updated.");
        await showChangeRequests(card, button.dataset.deliverableId);
      }
    } catch (error) { notify(error.message || "The operation failed.", true); }
    finally { if (button.isConnected) button.disabled = false; }
  });

  load();
})();
