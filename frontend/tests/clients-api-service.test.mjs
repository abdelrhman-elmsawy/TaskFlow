import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import vm from "node:vm";

const source = await readFile(new URL("../js/services/api/clients-service.js", import.meta.url), "utf8");

function loadAdapter(fetchImpl) {
  const window = { fetch: fetchImpl };
  vm.runInNewContext(source, { window, URLSearchParams, encodeURIComponent, Error, TypeError });
  return window.TaskFlowClientsApi;
}

const workspaceId = "9f3c7d2a-8b41-4d16-9a52-3c7e1b5d8f20";

test("refuses requests until real identity configuration is supplied", async () => {
  const api = loadAdapter(async () => { throw new Error("fetch must not run"); });
  await assert.rejects(api.clients.list(), (error) => error.status === 0);
});

test("sends authenticated workspace-scoped client list requests", async () => {
  let captured;
  const api = loadAdapter(async (url, options) => {
    captured = { url, options };
    return {
      status: 200,
      ok: true,
      headers: { get: () => "application/json" },
      json: async () => ({ items: [], page: 2, pageSize: 5, totalCount: 0 })
    };
  });
  api.configure({
    baseUrl: "https://api.example.test///",
    getAccessToken: () => "ephemeral-access-token",
    getWorkspaceId: () => workspaceId
  });

  const result = await api.clients.list({ search: "Acme", status: "active", page: 2, pageSize: 5 });
  assert.equal(result.totalCount, 0);
  assert.equal(captured.url, "https://api.example.test/api/v1/workspaces/" + workspaceId + "/clients?status=active&page=2&pageSize=5&search=Acme");
  assert.equal(captured.options.headers.Authorization, "Bearer ephemeral-access-token");
  assert.equal(captured.options.method, "GET");
});

test("posts client data and returns the server response", async () => {
  let captured;
  const api = loadAdapter(async (url, options) => {
    captured = { url, options };
    return {
      status: 201,
      ok: true,
      headers: { get: () => "application/json" },
      json: async () => ({ id: "client-guid", name: "Acme" })
    };
  });
  api.configure({
    baseUrl: "https://api.example.test",
    getAccessToken: () => "access-token",
    getWorkspaceId: () => workspaceId
  });
  const body = {
    name: "Acme Contact",
    company: "Acme",
    email: "contact@acme.test",
    relationship: "corporate"
  };
  const result = await api.clients.create(body);
  assert.equal(result.id, "client-guid");
  assert.equal(captured.options.method, "POST");
  assert.deepEqual(JSON.parse(captured.options.body), body);
  assert.equal(captured.options.headers["Content-Type"], "application/json");
});

test("surfaces API authorization errors without substituting demo data", async () => {
  const api = loadAdapter(async () => ({
    status: 401,
    ok: false,
    headers: { get: () => "application/json" },
    json: async () => ({ error: "Unauthorized" })
  }));
  api.configure({
    baseUrl: "https://api.example.test",
    getAccessToken: () => "expired-token",
    getWorkspaceId: () => workspaceId
  });
  await assert.rejects(api.clients.list(), (error) =>
    error.status === 401 && error.message === "Unauthorized"
  );
});

test("does not call the API when no authenticated token is available", async () => {
  let called = false;
  const api = loadAdapter(async () => { called = true; });
  api.configure({
    baseUrl: "https://api.example.test",
    getAccessToken: () => null,
    getWorkspaceId: () => workspaceId
  });
  await assert.rejects(api.clients.list(), (error) => error.status === 401);
  assert.equal(called, false);
});

test("Eman client page scripts parse and use no demo client service", async () => {
  const pageScripts = [
    "../js/pages/clients/clients-list-api.js",
    "../js/pages/clients/add-client-api.js",
    "../js/pages/clients/edit-client-api.js",
    "../js/pages/clients/client-details-api.js"
  ];
  for (const relativePath of pageScripts) {
    const pageSource = await readFile(new URL(relativePath, import.meta.url), "utf8");
    assert.doesNotThrow(() => new vm.Script(pageSource), relativePath);
    assert.match(pageSource, /TaskFlowClientsApi/);
    assert.doesNotMatch(pageSource, /DEMO_USERS|cli-1|demo-action|example\.com/);
  }
});

test("Eman client pages load the real API adapter instead of a mock service", async () => {
  const pages = [
    "../pages/app/clients/index.html",
    "../pages/app/clients/create.html",
    "../pages/app/clients/edit.html",
    "../pages/app/clients/details.html"
  ];
  for (const relativePath of pages) {
    const html = await readFile(new URL(relativePath, import.meta.url), "utf8");
    assert.match(html, /services\/api\/clients-service\.js/);
    assert.doesNotMatch(html, /services\/mock\/clients-service\.js/);
  }
});

test("client details page exposes live contact CRUD actions", async () => {
  const page = await readFile(new URL("../js/pages/clients/client-details-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /api\.clients\.contacts\.list/);
  assert.match(page, /api\.clients\.contacts\.create/);
  assert.match(page, /api\.clients\.contacts\.update/);
  assert.match(page, /api\.clients\.contacts\.remove/);
  assert.match(page, /isPrimary/);
  assert.match(page, /data-edit-contact/);
  assert.match(page, /data-delete-contact/);
});

test("client details activity is paginated through the real API and contact feedback preserves operation type", async () => {
  const page = await readFile(new URL("../js/pages/clients/client-details-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /api\.clients\.activity\(id, \{ page: activityPage, pageSize: activityPageSize \}\)/);
  assert.match(page, /previousActivityPage/);
  assert.match(page, /nextActivityPage/);
  assert.match(page, /const isEdit = Boolean\(contactEditorId\)/);
  assert.match(page, /toast\(isEdit \? "Contact updated\." : "Contact added\."\)/);
});

test("client invitation page submits a real invitation through the API adapter", async () => {
  const page = await readFile(new URL("../js/pages/clients/invite-client-api.js", import.meta.url), "utf8");
  const html = await readFile(new URL("../pages/app/clients/invite.html", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /api\.clients\.get/);
  assert.match(page, /api\.clients\.invitations\.create/);
  assert.match(page, /api\.projects\.list/);
  assert.match(page, /api\.clients\.projectAccess\.grant/);
  assert.match(page, /api\.clients\.projectAccess\.revoke/);
  assert.match(page, /api\.clients\.users\.list/);
  assert.match(page, /api\.clients\.users\.revoke/);
  assert.match(page, /Send Invitation/);
  assert.match(page, /expiresAtUtc/);
  assert.doesNotMatch(page, /createInvitation|mock-invitation-service|No invitation has been created or sent/);
  assert.match(html, /services\/api\/clients-service\.js/);
  assert.doesNotMatch(html, /services\/mock\/clients-service\.js|invite-client\.js/);
});

test("client portal is connected to real client APIs and does not load mock identity", async () => {
  const html = await readFile(new URL("../pages/client-portal/index.html", import.meta.url), "utf8");
  const page = await readFile(new URL("../js/pages/client-portal.js", import.meta.url), "utf8");
  assert.match(html, /services\/api\/clients-service\.js/);
  assert.match(html, /js\/pages\/client-portal\.js/);
  assert.match(html, /taskflow-api-base-url/);
  assert.match(page, /api\.clientPortal\.clients\.list/);
  assert.match(page, /api\.clientPortal\.projects\.list/);
  assert.match(page, /api\.clientPortal\.projects\.get/);
  assert.match(page, /api\.clientPortal\.deliverables\.list/);
  assert.match(page, /View project details/);
  assert.doesNotMatch(html + page, /mock-auth-service|Demo session active|sample client/i);
});

test("client list cancels stale requests and keeps pagination controls bounded", async () => {
  const page = await readFile(new URL("../js/pages/clients/clients-list-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /requestVersion/);
  assert.match(page, /abortController\.abort\(\)/);
  assert.match(page, /signal: state\.abortController\.signal/);
  assert.match(page, /const first = Math\.max\(1, Math\.min\(state\.page - 2, pages - 4\)\)/);
  assert.match(page, /const last = Math\.min\(pages, first \+ 4\)/);
});


test("client details uses real whitespace and email validation expressions", async () => {
  const page = await readFile(new URL("../js/pages/clients/client-details-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.ok(page.includes(String.raw`split(/\s+/)`));
  assert.ok(page.includes(String.raw`/^[^\s@]+@[^\s@]+\.[^\s@]+$/`));
});


test("mobile client cards expose archive and restore actions with status guards", async () => {
  const page = await readFile(new URL("../js/pages/clients/clients-list-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /data-archive-client=.*client\.id/);
  assert.match(page, /data-restore-client=.*client\.id/);
  assert.match(page, /client\.status === "archived" \? "disabled" : ""/);
  assert.match(page, /client\.status !== "archived" \? "disabled" : ""/);
});


test("client details remain loadable when the activity endpoint fails", async () => {
  const page = await readFile(new URL("../js/pages/clients/client-details-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /\[client, contacts\] = await Promise\.all\(\[/);
  assert.doesNotMatch(page, /\[client, contacts, activity\] = await Promise\.all/);
  assert.match(page, /await loadActivity\(\)/);
  assert.match(page, /host\.textContent = error\.message \|\| "Unable to load client activity\."/);
});


test("client list action buttons expose client-specific accessible names on desktop and mobile", async () => {
  const page = await readFile(new URL("../js/pages/clients/clients-list-api.js", import.meta.url), "utf8");
  assert.match(page, /aria-label="View \$\{escapeHtml\(client\.name\)\}"/);
  assert.match(page, /aria-label="Edit \$\{escapeHtml\(client\.name\)\}"/);
  assert.match(page, /aria-label="Archive \$\{escapeHtml\(client\.name\)\}"/);
  assert.match(page, /aria-label="Restore \$\{escapeHtml\(client\.name\)\}"/);
  assert.equal(page.split('aria-label="View ${escapeHtml(client.name)}"').length - 1, 2);
});


test("client list pagination identifies page buttons and the current page accessibly", async () => {
  const page = await readFile(new URL("../js/pages/clients/clients-list-api.js", import.meta.url), "utf8");
  assert.match(page, /setAttribute\("aria-label", `Go to page \$\{p\}`\)/);
  assert.match(page, /setAttribute\("aria-current", "page"\)/);
  assert.match(page, /setAttribute\("aria-label", `Go to page \$\{pages\}`\)/);
});

test("all client, contact, archive, restore, and activity adapter operations use their real HTTP contracts", async () => {
  const calls = [];
  const api = loadAdapter(async (url, options) => {
    calls.push({ url, options });
    const status = options.method === "DELETE" ? 204 : 200;
    return {
      status,
      ok: true,
      headers: { get: () => status === 204 ? "" : "application/json" },
      json: async () => ({ ok: true }),
      text: async () => ""
    };
  });
  api.configure({
    baseUrl: "https://api.example.test",
    getAccessToken: () => "access-token",
    getWorkspaceId: () => workspaceId
  });

  await api.clients.get("client/one");
  await api.clients.update("client/one", { name: "Updated" });
  await api.clients.archive("client/one");
  await api.clients.restore("client/one");
  await api.clients.contacts.list("client/one");
  await api.clients.contacts.create("client/one", { name: "Contact" });
  await api.clients.contacts.update("client/one", "contact/one", { name: "Changed" });
  const removed = await api.clients.contacts.remove("client/one", "contact/one");
  await api.clients.activity("client/one", { page: 3, pageSize: 7 });

  assert.equal(removed, null);
  assert.deepEqual(calls.map(({ options }) => options.method),
    ["GET", "PUT", "POST", "POST", "GET", "POST", "PUT", "DELETE", "GET"]);
  assert.deepEqual(calls.map(({ url }) => url), [
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/archive`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/restore`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/contacts`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/contacts`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/contacts/contact%2Fone`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/contacts/contact%2Fone`,
    `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client%2Fone/activity?page=3&pageSize=7`
  ]);
  for (const { options } of calls) {
    assert.equal(options.headers.Authorization, "Bearer access-token");
  }
  assert.deepEqual(JSON.parse(calls[1].options.body), { name: "Updated" });
  assert.deepEqual(JSON.parse(calls[5].options.body), { name: "Contact" });
  assert.deepEqual(JSON.parse(calls[6].options.body), { name: "Changed" });
});



test("global client portal and invitation acceptance calls work without a workspace context", async () => {
  const calls = [];
  const api = loadAdapter(async (url, options) => {
    calls.push({ url, options });
    return {
      status: url.endsWith("/accept") || url.endsWith("/decline") ? 204 : 200,
      ok: true,
      headers: { get: () => "application/json" },
      json: async () => url.endsWith("/client-invitations/opaque-token")
        ? ({ clientName: "Acme", email: "client@example.test" })
        : url.endsWith("/client-portal/clients")
          ? ([{ clientId: "client-one", clientName: "Acme" }])
          : ([])
    };
  });
  api.configure({ baseUrl: "https://api.example.test", getAccessToken: () => "client-token" });

  const details = await api.clients.invitations.get("opaque-token");
  const linkedClients = await api.clientPortal.clients.list();
  const accepted = await api.clients.invitations.accept("opaque-token");
  const declined = await api.clients.invitations.decline("opaque-token");
  const projects = await api.clientPortal.projects.list("client/one");
  await api.clientPortal.activity("client/one", { page: 2, pageSize: 5 });
  const changeRequests = await api.clientPortal.deliverables.changeRequests("client/one", "project-one", "deliverable-one");

  assert.equal(details.clientName, "Acme");
  assert.deepEqual(linkedClients, [{ clientId: "client-one", clientName: "Acme" }]);
  assert.equal(accepted, null);
  assert.equal(declined, null);
  assert.deepEqual(projects, []);
  assert.deepEqual(changeRequests, []);
  assert.equal(calls[0].url, "https://api.example.test/api/v1/client-invitations/opaque-token");
  assert.equal(calls[0].options.headers.Authorization, undefined);
  assert.equal(calls[1].url, "https://api.example.test/api/v1/client-portal/clients");
  assert.equal(calls[1].options.headers.Authorization, "Bearer client-token");
  assert.equal(calls[2].url, "https://api.example.test/api/v1/client-invitations/accept");
  assert.deepEqual(JSON.parse(calls[2].options.body), { token: "opaque-token" });
  assert.equal(calls[3].url, "https://api.example.test/api/v1/client-invitations/decline");
  assert.equal(calls[4].url, "https://api.example.test/api/v1/client-portal/clients/client%2Fone/projects");
  assert.equal(calls[5].url, "https://api.example.test/api/v1/client-portal/clients/client%2Fone/activity?page=2&pageSize=5");
  assert.equal(calls[6].url, "https://api.example.test/api/v1/client-portal/clients/client%2Fone/projects/project-one/deliverables/deliverable-one/change-requests");
  for (const call of calls.slice(2)) assert.equal(call.options.headers.Authorization, "Bearer client-token");
});

test("workspace invitation and project grant operations use the workspace-scoped routes", async () => {
  const calls = [];
  const api = loadAdapter(async (url, options) => {
    calls.push({ url, options });
    return { status: 201, ok: true, headers: { get: () => "application/json" }, json: async () => ({ id: "invite-id" }) };
  });
  api.configure({
    baseUrl: "https://api.example.test",
    getAccessToken: () => "team-token",
    getWorkspaceId: () => workspaceId
  });
  await api.clients.invitations.create("client-one", "person@example.test");
  await api.clients.projectAccess.grant("client-one", "project-one");
  await api.clients.projectAccess.revoke("client-one", "project-one");
  await api.clients.users.list("client-one");
  await api.clients.users.revoke("client-one", "user-one");
  assert.equal(calls[0].url, `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client-one/invitations`);
  assert.deepEqual(JSON.parse(calls[0].options.body), { email: "person@example.test" });
  assert.equal(calls[1].url, `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client-one/projects/project-one/access`);
  assert.equal(calls[2].url, `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client-one/projects/project-one/access`);
  assert.equal(calls[2].options.method, "DELETE");
  assert.equal(calls[3].url, `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client-one/users`);
  assert.equal(calls[4].url, `https://api.example.test/api/v1/workspaces/${workspaceId}/clients/client-one/users/user-one`);
  assert.equal(calls[4].options.method, "DELETE");
});


test("invitation acceptance page validates the server token and uses authenticated accept or decline", async () => {
  const page = await readFile(new URL("../js/pages/auth/client-invitation.js", import.meta.url), "utf8");
  const html = await readFile(new URL("../pages/auth/accept-client-invitation.html", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.match(page, /api\.clients\.invitations\.get/);
  assert.match(page, /api\.clients\.invitations\.accept/);
  assert.match(page, /api\.clients\.invitations\.decline/);
  assert.match(page, /TaskFlowIdentity/);
  assert.doesNotMatch(page, /mock-invitation-service|Globiq|demo/i);
  assert.match(html, /services\/api\/clients-service\.js/);
  assert.match(html, /taskflow-api-base-url/);
  assert.match(html, /name="referrer" content="no-referrer"/);
  assert.doesNotMatch(html, /Globiq Project|Trade Document Agent|Globiq Team/);
});


test("internal deliverables page is wired to create, upload, publish and manage change requests", async () => {
  const page = await readFile(new URL("../js/pages/clients/deliverables.js", import.meta.url), "utf8");
  const html = await readFile(new URL("../pages/app/clients/deliverables.html", import.meta.url), "utf8");
  const details = await readFile(new URL("../js/pages/clients/client-details-api.js", import.meta.url), "utf8");
  assert.doesNotThrow(() => new vm.Script(page));
  assert.doesNotThrow(() => new vm.Script(details));
  assert.match(page, /api\.clients\.deliverables\.list/);
  assert.match(page, /api\.clients\.deliverables\.create/);
  assert.match(page, /api\.clients\.deliverables\.update/);
  assert.match(page, /api\.clients\.deliverables\.uploadVersion/);
  assert.match(page, /changes-requested.*rejected/s);
  assert.match(page, /accept="\.pdf,\.png,\.jpg,\.jpeg,\.docx,\.xlsx,\.pptx,\.zip,\.txt"/);
  assert.doesNotMatch(page, /\.webp/);
  assert.match(page, /file\.size > 50 \* 1024 \* 1024/);
  assert.match(page, /api\.clients\.deliverables\.submit/);
  assert.match(page, /api\.clients\.deliverables\.publish/);
  assert.match(page, /api\.clients\.deliverables\.changeRequests/);
  assert.match(page, /api\.clients\.deliverables\.updateChangeRequest/);
  assert.match(page, /window\.setTimeout\(\(\) => URL\.revokeObjectURL\(url\), 1000\)/);
  assert.match(html, /services\/api\/clients-service\.js/);
  assert.match(html, /js\/pages\/clients\/deliverables\.js/);
  assert.match(details, /deliverables\.html\?id=/);
});
