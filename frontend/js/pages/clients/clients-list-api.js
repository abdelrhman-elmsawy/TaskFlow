(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const $ = (selector) => document.querySelector(selector);
  const state = { search: "", status: "all", page: 1, pageSize: 8, items: [], totalCount: 0, loading: false, requestVersion: 0, abortController: null };
  const tableBody = $("#clientsTableBody");
  const cardList = $("#clientCardList");
  const modal = $("#addClientModal");
  const form = $("#addClientForm");

  function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, (char) => ({
      "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
    })[char]);
  }
  function initials(name) {
    return String(name || "").trim().split(/\s+/).slice(0, 2).map((part) => part[0] || "").join("").toUpperCase();
  }
  function date(value) {
    if (!value) return "—";
    const parsed = new Date(value);
    return Number.isNaN(parsed.getTime()) ? "—" : new Intl.DateTimeFormat(undefined, { dateStyle: "medium" }).format(parsed);
  }
  function toast(message) {
    const region = $("#toastRegion");
    if (!region) return;
    const node = document.createElement("div");
    node.className = "toast";
    node.textContent = message;
    region.append(node);
    window.setTimeout(() => node.remove(), 3500);
  }
  function showState(message, isError = false) {
    const row = `<tr><td colspan="9" class="api-state ${isError ? "error" : ""}">${escapeHtml(message)}</td></tr>`;
    tableBody.innerHTML = row;
    cardList.innerHTML = `<p class="api-state ${isError ? "error" : ""}">${escapeHtml(message)}</p>`;
  }
  function renderPagination() {
    const pages = Math.max(1, Math.ceil(state.totalCount / state.pageSize));
    const numbers = $("#pageNumbers");
    numbers.replaceChildren();
    const first = Math.max(1, Math.min(state.page - 2, pages - 4));
    const last = Math.min(pages, first + 4);
    if (first > 1) {
      const firstButton = document.createElement("button");
      firstButton.type = "button"; firstButton.className = "page-number"; firstButton.textContent = "1"; firstButton.setAttribute("aria-label", "Go to page 1");
      firstButton.addEventListener("click", () => { state.page = 1; load(); });
      numbers.append(firstButton);
      if (first > 2) { const dots = document.createElement("span"); dots.textContent = "…"; dots.setAttribute("aria-hidden", "true"); numbers.append(dots); }
    }
    for (let p = first; p <= last; p += 1) {
      const button = document.createElement("button");
      button.type = "button";
      button.className = "page-number" + (p === state.page ? " active" : "");
      button.textContent = String(p);
      button.setAttribute("aria-label", `Go to page ${p}`);
      if (p === state.page) button.setAttribute("aria-current", "page");
      button.addEventListener("click", () => { state.page = p; load(); });
      numbers.append(button);
    }
    if (last < pages) {
      if (last < pages - 1) { const dots = document.createElement("span"); dots.textContent = "…"; dots.setAttribute("aria-hidden", "true"); numbers.append(dots); }
      const lastButton = document.createElement("button");
      lastButton.type = "button"; lastButton.className = "page-number"; lastButton.textContent = String(pages); lastButton.setAttribute("aria-label", `Go to page ${pages}`);
      lastButton.addEventListener("click", () => { state.page = pages; load(); });
      numbers.append(lastButton);
    }
    $("#previousPage").disabled = state.page <= 1 || state.loading;
    $("#nextPage").disabled = state.page >= pages || state.loading;
  }
  function render() {
    if (!state.items.length) {
      showState("No clients found for the selected filters.");
    } else {
      tableBody.innerHTML = state.items.map((client) => {
        const status = escapeHtml(client.status);
        return `<tr>
          <td><input type="checkbox" aria-label="Select ${escapeHtml(client.name)}" disabled></td>
          <td><div class="client-cell"><span class="client-avatar">${escapeHtml(initials(client.name))}</span><span class="client-copy"><strong>${escapeHtml(client.name)}</strong><span>${escapeHtml(client.jobTitle || "—")}</span></span></div></td>
          <td>${escapeHtml(client.company)}</td>
          <td><div class="contact-copy"><span class="contact-row"><strong>${escapeHtml(client.email)}</strong></span><span class="contact-row">${escapeHtml(client.phone || "—")}</span></div></td>
          <td>Not linked</td>
          <td><span class="status ${status}">${escapeHtml(status.charAt(0).toUpperCase() + status.slice(1))}</span></td>
          <td>${date(client.createdAtUtc)}</td>
          <td>—</td>
          <td><div class="row-actions">
            <button class="row-action" type="button" data-view-client="${escapeHtml(client.id)}" aria-label="View ${escapeHtml(client.name)}"><i data-lucide="eye"></i></button>
            <button class="row-action" type="button" data-edit-client="${escapeHtml(client.id)}" aria-label="Edit ${escapeHtml(client.name)}"><i data-lucide="pencil"></i></button>
            <button class="row-action" type="button" data-archive-client="${escapeHtml(client.id)}" aria-label="Archive ${escapeHtml(client.name)}" ${status === "archived" ? "disabled" : ""}><i data-lucide="archive"></i></button>
            <button class="row-action" type="button" data-restore-client="${escapeHtml(client.id)}" aria-label="Restore ${escapeHtml(client.name)}" ${status !== "archived" ? "disabled" : ""}><i data-lucide="rotate-ccw"></i></button>
          </div></td>
        </tr>`;
      }).join("");
      cardList.innerHTML = state.items.map((client) => `<article class="client-card">
        <header class="client-card-header"><div class="client-card-identity"><span class="client-avatar">${escapeHtml(initials(client.name))}</span><span class="client-card-title"><strong>${escapeHtml(client.name)}</strong><span>${escapeHtml(client.company)}</span></span></div><span class="status ${escapeHtml(client.status)}">${escapeHtml(client.status)}</span></header>
        <div class="client-card-details"><div class="client-card-detail"><span>Email</span><strong>${escapeHtml(client.email)}</strong></div><div class="client-card-detail"><span>Phone</span><strong>${escapeHtml(client.phone || "—")}</strong></div><div class="client-card-detail"><span>Created</span><strong>${date(client.createdAtUtc)}</strong></div></div>
        <div class="client-card-actions"><button class="row-action" type="button" data-view-client="${escapeHtml(client.id)}" aria-label="View ${escapeHtml(client.name)}"><i data-lucide="eye"></i></button><button class="row-action" type="button" data-edit-client="${escapeHtml(client.id)}" aria-label="Edit ${escapeHtml(client.name)}"><i data-lucide="pencil"></i></button><button class="row-action" type="button" data-archive-client="${escapeHtml(client.id)}" aria-label="Archive ${escapeHtml(client.name)}" ${client.status === "archived" ? "disabled" : ""}><i data-lucide="archive"></i></button><button class="row-action" type="button" data-restore-client="${escapeHtml(client.id)}" aria-label="Restore ${escapeHtml(client.name)}" ${client.status !== "archived" ? "disabled" : ""}><i data-lucide="rotate-ccw"></i></button></div>
      </article>`).join("");
    }
    $("#resultsCount").textContent = state.totalCount
      ? `Showing ${(state.page - 1) * state.pageSize + 1} - ${Math.min(state.page * state.pageSize, state.totalCount)} of ${state.totalCount} clients`
      : "Showing 0 clients";
    $("#clientCountBadge").textContent = `${state.totalCount} Clients`;
    $("#totalClientsSummary").textContent = String(state.totalCount);
    $("#activeClientsSummary").textContent = "—";
    $("#pendingInvitationsSummary").textContent = "—";
    renderPagination();
    if (window.lucide) window.lucide.createIcons({ attrs: { "aria-hidden": "true" } });
  }
  async function load() {
    if (!api) { showState("The real Clients API adapter is not loaded.", true); return; }
    const requestVersion = ++state.requestVersion;
    if (state.abortController) state.abortController.abort();
    state.abortController = new AbortController();
    state.loading = true;
    showState("Loading clients from TaskFlow…");
    try {
      const result = await api.clients.list({
        search: state.search, status: state.status, page: state.page, pageSize: state.pageSize,
        signal: state.abortController.signal
      });
      if (requestVersion !== state.requestVersion) return;
      state.items = Array.isArray(result.items) ? result.items : [];
      state.totalCount = Number(result.totalCount) || 0;
      render();
    } catch (error) {
      if (requestVersion !== state.requestVersion || error.name === "AbortError") return;
      state.items = [];
      state.totalCount = 0;
      showState(error.message || "Unable to load clients from the server.", true);
      $("#resultsCount").textContent = "Clients could not be loaded";
      $("#clientCountBadge").textContent = "Unavailable";
      $("#totalClientsSummary").textContent = "—";
      $("#activeClientsSummary").textContent = "—";
      $("#pendingInvitationsSummary").textContent = "—";
    } finally {
      if (requestVersion === state.requestVersion) {
        state.loading = false;
        state.abortController = null;
        renderPagination();
      }
    }
  }
  function openModal() {
    modal.classList.add("open");
    modal.setAttribute("aria-hidden", "false");
    document.body.style.overflow = "hidden";
    form.elements.name.focus();
  }
  function closeModal() {
    modal.classList.remove("open");
    modal.setAttribute("aria-hidden", "true");
    document.body.style.overflow = "";
    form.reset();
  }

  $("#addClientButton").addEventListener("click", openModal);
  document.querySelectorAll("[data-close-modal]").forEach((button) => button.addEventListener("click", closeModal));
  modal.addEventListener("click", (event) => { if (event.target === modal) closeModal(); });
  $("#statusFilter").addEventListener("change", (event) => { state.status = event.target.value; state.page = 1; load(); });
  $("#clientSearch").addEventListener("input", (event) => {
    state.search = event.target.value;
    state.page = 1;
    window.clearTimeout(window.__taskflowClientSearchTimer);
    window.__taskflowClientSearchTimer = window.setTimeout(load, 250);
  });
  $("#pageSize").addEventListener("change", (event) => { state.pageSize = Number(event.target.value); state.page = 1; load(); });
  $("#previousPage").addEventListener("click", () => { if (state.page > 1) { state.page -= 1; load(); } });
  $("#nextPage").addEventListener("click", () => { if (state.page * state.pageSize < state.totalCount) { state.page += 1; load(); } });
  $("#resetFilters").addEventListener("click", () => {
    state.search = ""; state.status = "all"; state.page = 1;
    $("#clientSearch").value = ""; $("#statusFilter").value = "all";
    load();
  });
  $("#relationshipFilter").closest("label").hidden = true;
  $("#projectFilter").closest("label").hidden = true;
  $("#exportButton").disabled = true;
  $("#exportButton").title = "Export is unavailable until a server export endpoint is implemented.";

  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    const data = new FormData(form);
    const payload = {
      name: String(data.get("name") || "").trim(),
      company: String(data.get("company") || "").trim(),
      email: String(data.get("email") || "").trim(),
      phone: String(data.get("phone") || "").trim() || null,
      jobTitle: String(data.get("jobTitle") || "").trim() || null,
      notes: String(data.get("notes") || "").trim() || null,
      relationship: "corporate"
    };
    if (!payload.name || !payload.company || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(payload.email)) {
      toast("Enter a name, company and valid email address.");
      return;
    }
    const submit = form.querySelector('button[type="submit"]');
    submit.disabled = true;
    try {
      const created = await api.clients.create(payload);
      closeModal();
      state.page = 1;
      await load();
      toast("Client saved to the TaskFlow database.");
      if (created && created.id) window.location.href = "details.html?id=" + encodeURIComponent(created.id);
    } catch (error) {
      toast(error.message || "The server could not save this client.");
    } finally {
      submit.disabled = false;
    }
  });

  document.addEventListener("click", async (event) => {
    const view = event.target.closest("[data-view-client]");
    const edit = event.target.closest("[data-edit-client]");
    const archive = event.target.closest("[data-archive-client]");
    const restore = event.target.closest("[data-restore-client]");
    if (view) window.location.href = "details.html?id=" + encodeURIComponent(view.dataset.viewClient);
    if (edit) window.location.href = "edit.html?id=" + encodeURIComponent(edit.dataset.editClient);
    const action = archive || restore;
    if (action) {
      if (archive && !window.confirm("Archive this client?")) return;
      action.disabled = true;
      try {
        if (archive) await api.clients.archive(archive.dataset.archiveClient);
        else await api.clients.restore(restore.dataset.restoreClient);
        toast(archive ? "Client archived." : "Client restored.");
        await load();
      } catch (error) {
        toast(error.message || "The server could not update this client.");
      } finally { action.disabled = false; }
    }
  });
  $("#selectAll").disabled = true;
  load();
  const menuToggle = $("#menuToggle"), sidebar = $("#primarySidebar"), overlay = $("#sidebarOverlay");
  menuToggle.addEventListener("click", () => {
    const open = sidebar.classList.toggle("open");
    overlay.classList.toggle("open", open);
    menuToggle.setAttribute("aria-expanded", String(open));
  });
  overlay.addEventListener("click", () => {
    sidebar.classList.remove("open"); overlay.classList.remove("open");
    menuToggle.setAttribute("aria-expanded", "false");
  });
})();
