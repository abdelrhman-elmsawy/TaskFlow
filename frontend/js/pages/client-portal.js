(function () {
  "use strict";
  const api = window.TaskFlowClientsApi;
  const root = document.getElementById("portalContent");
  const baseUrl = document.querySelector('meta[name="taskflow-api-base-url"]')?.content?.trim()
    || window.TASKFLOW_API_BASE_URL;
  const make = (tag, cls, value) => {
    const node = document.createElement(tag);
    if (cls) node.className = cls;
    if (value !== undefined && value !== null) node.textContent = String(value);
    return node;
  };
  function message(title, detail, error = false) {
    root.replaceChildren();
    const card = make("section", "panel-box portal-message");
    card.append(make("h2", "", title), make("p", "", detail));
    if (error) {
      const login = make("a", "btn btn-outline btn-lg", "Go to Sign In");
      login.href = "../../pages/auth/login.html";
      card.append(login);
    }
    root.append(card);
  }
  async function showClient(client) {
    root.replaceChildren();
    const heading = make("section", "portal-section");
    heading.append(make("h2", "", client.clientName), make("p", "muted", client.company || ""));
    const back = make("button", "btn btn-outline", "All client accounts");
    back.type = "button";
    back.addEventListener("click", init);
    heading.append(back);
    root.append(heading);

    const projects = await api.clientPortal.projects.list(client.clientId);
    const activity = await api.clientPortal.activity(client.clientId);
    const projectSection = make("section", "portal-section");
    projectSection.append(make("h2", "", "Shared projects"),
      make("p", "muted", "Only projects explicitly shared with this client are shown."));
    if (!projects.length) projectSection.append(make("p", "muted", "No active projects have been shared with this account."));
    for (const project of projects) {
      const card = make("article", "portal-card");
      card.append(make("h3", "", project.projectName));
      if (project.description) card.append(make("p", "", project.description));
      card.append(make("p", "muted", project.publishedDeliverableCount + " published deliverables"));
      const open = make("button", "btn btn-primary", "View project details");
      open.type = "button";
      open.addEventListener("click", async () => {
        open.disabled = true;
        try {
          const details = await api.clientPortal.projects.get(client.clientId, project.projectId);
          card.querySelector(".portal-project-details")?.remove();
          const summary = make("section", "portal-project-details");
          summary.append(
            make("p", "", details.description || "No additional project description."),
            make("time", "muted", "Updated " + new Date(details.updatedAtUtc).toLocaleString()),
            make("p", "muted", details.publishedDeliverableCount + " published deliverables")
          );
          const deliverablesButton = make("button", "btn btn-outline", "View deliverables");
          deliverablesButton.type = "button";
          deliverablesButton.addEventListener("click", async () => {
            deliverablesButton.disabled = true;
            try { await showDeliverables(client.clientId, project.projectId, card); }
            catch (error) { summary.append(make("p", "error", error.message || "Unable to load deliverables.")); }
            finally { deliverablesButton.disabled = false; }
          });
          summary.append(deliverablesButton);
          card.append(summary);
        } catch (error) {
          card.append(make("p", "error", error.message || "Unable to load project details."));
        } finally { open.disabled = false; }
      });
      card.append(open);
      projectSection.append(card);
    }
    root.append(projectSection);

    const activitySection = make("section", "portal-section");
    activitySection.append(make("h2", "", "Recent activity"));
    if (!activity.length) activitySection.append(make("p", "muted", "No shared activity yet."));
    else {
      const list = make("ul", "portal-activity");
      activity.forEach(item => {
        const row = make("li", "portal-activity__item");
        row.append(make("strong", "", item.summary),
          make("time", "", new Date(item.occurredAtUtc).toLocaleString()));
        list.append(row);
      });
      activitySection.append(list);
    }
    root.append(activitySection);
  }

  async function showDeliverables(clientId, projectId, host) {
    const old = host.querySelector(".portal-deliverables");
    if (old) old.remove();
    const section = make("section", "portal-deliverables");
    section.append(make("h4", "", "Published deliverables"));
    host.append(section);
    const deliverables = await api.clientPortal.deliverables.list(clientId, projectId);
    if (!deliverables.length) {
      section.append(make("p", "muted", "No published deliverables yet."));
      return;
    }
    for (const deliverable of deliverables) {
      const item = make("article", "portal-deliverable");
      item.append(make("h4", "", deliverable.title));
      if (deliverable.description) item.append(make("p", "", deliverable.description));
      item.append(make("span", "portal-status", deliverable.status));
      const versions = make("ul", "portal-versions");
      deliverable.versions.forEach(version => {
        const row = make("li", "");
        const download = make("button", "btn btn-outline",
          "Download " + version.fileName + " (v" + version.versionNumber + ")");
        download.type = "button";
        download.addEventListener("click", async () => {
          download.disabled = true;
          try {
            const blob = await api.clientPortal.deliverables.downloadVersion(
              clientId, projectId, deliverable.id, version.id);
            const url = URL.createObjectURL(blob);
            const anchor = make("a", "");
            anchor.href = url;
            anchor.download = version.fileName;
            document.body.append(anchor);
            anchor.click();
            anchor.remove();
            window.setTimeout(() => URL.revokeObjectURL(url), 1000);
          } catch (error) { item.append(make("p", "error", error.message || "Download failed.")); }
          finally { download.disabled = false; }
        });
        row.append(download);
        versions.append(row);
      });
      item.append(versions);
      const changeRequests = await api.clientPortal.deliverables.changeRequests(clientId, projectId, deliverable.id);
      const requestSection = make("section", "portal-change-requests");
      requestSection.append(make("h5", "", "Change requests"));
      if (!changeRequests.length) requestSection.append(make("p", "muted", "No change requests yet."));
      else changeRequests.forEach(request => {
        const requestCard = make("article", "portal-change-request");
        requestCard.append(make("p", "", request.description),
          make("span", "portal-status", request.status),
          make("time", "muted", new Date(request.createdAtUtc).toLocaleString()));
        if (request.resolvedAtUtc) requestCard.append(make("p", "muted", "Updated " + new Date(request.resolvedAtUtc).toLocaleString()));
        requestSection.append(requestCard);
      });
      item.append(requestSection);
      if (deliverable.status === "published" && deliverable.versions.length) {
        const comment = make("textarea", "portal-review-comment");
        comment.rows = 2;
        comment.maxLength = 2000;
        comment.placeholder = "Comment (required when requesting changes)";
        item.append(comment);
        const actions = make("div", "portal-review-actions");
        for (const decision of ["approved", "changes-requested", "rejected"]) {
          const button = make("button", "btn btn-outline", decision.replace("-", " "));
          button.type = "button";
          button.addEventListener("click", async () => {
            if (decision === "changes-requested" && !comment.value.trim()) { comment.focus(); return; }
            button.disabled = true;
            try {
              await api.clientPortal.deliverables.review(clientId, projectId, deliverable.id, {
                versionId: deliverable.versions[0].id,
                decision,
                comment: comment.value.trim() || null,
                idempotencyKey: crypto.randomUUID()
              });
              await showDeliverables(clientId, projectId, host);
            } catch (error) {
              item.append(make("p", "error", error.message || "Review could not be submitted."));
              button.disabled = false;
            }
          });
          actions.append(button);
        }
        item.append(actions);
      }
      section.append(item);
    }
  }

  async function init() {
    if (!baseUrl) {
      message("Client portal is not configured",
        "The application administrator must set the TaskFlow API base URL before client data can be loaded.", true);
      return;
    }
    try {
      api.configure({
        baseUrl,
        getAccessToken: () => window.TaskFlowIdentity?.getAccessToken?.() ?? null
      });
      const clients = await api.clientPortal.clients.list();
      if (!clients.length) {
        message("No client access is linked",
          "Accept a valid client invitation using the verified email address it was sent to.");
        return;
      }
      root.replaceChildren(make("h2", "", "Your client accounts"));
      const list = make("div", "portal-client-list");
      clients.forEach(client => {
        const card = make("article", "portal-card");
        card.append(make("h3", "", client.clientName));
        if (client.company) card.append(make("p", "muted", client.company));
        const open = make("button", "btn btn-primary", "Open portal");
        open.type = "button";
        open.addEventListener("click", async () => {
          open.disabled = true;
          try { await showClient(client); }
          catch (error) { message("Unable to load client portal", error.message || "The server could not load this client.", true); }
        });
        card.append(open);
        list.append(card);
      });
      root.append(list);
    } catch (error) {
      message(error.status === 401 ? "Sign in to continue" : "Client portal is unavailable",
        error.message || "The server could not load your client access.", true);
    }
  }
  init();
})();
