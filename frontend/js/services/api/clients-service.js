/* Real Clients API adapter.
 * Authentication is injected by the identity integration in memory.
 * This module deliberately has no demo data, local token storage, or fallback.
 */
(function (root) {
  "use strict";

  let configuration = null;

  class ApiError extends Error {
    constructor(message, status, details) {
      super(message);
      this.name = "ApiError";
      this.status = status;
      this.details = details;
    }
  }

  function configure(options) {
    if (!options || typeof options.baseUrl !== "string" || !options.baseUrl.trim()) {
      throw new TypeError("A real TaskFlow API baseUrl is required.");
    }
    if (typeof options.getAccessToken !== "function") {
      throw new TypeError("An in-memory access-token provider is required.");
    }
    if (options.getWorkspaceId !== undefined && typeof options.getWorkspaceId !== "function") {
      throw new TypeError("getWorkspaceId must be a function when supplied.");
    }

    configuration = {
      baseUrl: options.baseUrl.replace(/\/+$/, ""),
      getAccessToken: options.getAccessToken,
      getWorkspaceId: options.getWorkspaceId || null,
      fetch: options.fetch || root.fetch.bind(root)
    };
  }

  function requireConfiguration() {
    if (!configuration) {
      throw new ApiError("Clients are unavailable until the real identity and API configuration is connected.", 0);
    }
    return configuration;
  }

  async function send(path, options = {}, workspaceScoped = false) {
    const config = requireConfiguration();
    const token = options.allowAnonymous ? null : await config.getAccessToken();
    if (!options.allowAnonymous && (typeof token !== "string" || !token.trim())) {
      throw new ApiError("Your session is not authenticated. Sign in again to continue.", 401);
    }

    let url = config.baseUrl + "/api/v1";
    if (workspaceScoped) {
      if (typeof config.getWorkspaceId !== "function") {
        throw new ApiError("Select an authenticated workspace to use this operation.", 400);
      }
      const workspaceId = await config.getWorkspaceId();
      if (typeof workspaceId !== "string" ||
          !/^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(workspaceId)) {
        throw new ApiError("No valid workspace is selected for this session.", 400);
      }
      url += "/workspaces/" + encodeURIComponent(workspaceId);
    }
    url += path;

    const jsonBody = options.body !== undefined && options.rawBody === undefined;
    const response = await config.fetch(url, {
      method: options.method || "GET",
      headers: {
        Accept: options.responseType === "blob" ? "*/*" : "application/json",
        ...(token ? { Authorization: "Bearer " + token } : {}),
        ...(jsonBody ? { "Content-Type": "application/json" } : {}),
        ...options.headers
      },
      ...(jsonBody ? { body: JSON.stringify(options.body) } : {}),
      ...(options.rawBody === undefined ? {} : { body: options.rawBody }),
      signal: options.signal
    });

    if (response.status === 204) return null;
    if (options.responseType === "blob") {
      if (!response.ok) throw new ApiError("The server could not complete the request.", response.status);
      return response.blob();
    }
    const contentType = response.headers && response.headers.get
      ? response.headers.get("content-type") || ""
      : "";
    const payload = contentType.includes("application/json")
      ? await response.json()
      : await response.text();
    if (!response.ok) {
      const message = payload && typeof payload === "object" && (payload.error || payload.title || payload.message)
        ? (payload.error || payload.title || payload.message)
        : "The server could not complete the request.";
      throw new ApiError(message, response.status, payload);
    }
    return payload;
  }

  function request(path, options = {}) {
    return send(path, options, true);
  }

  function requestGlobal(path, options = {}) {
    return send(path, options, false);
  }

  function clientPath(clientId = "") {
    return "/clients" + (clientId ? "/" + encodeURIComponent(clientId) : "");
  }

  const clients = {
    list({ search = "", status = "all", page = 1, pageSize = 10, signal } = {}) {
      const query = new URLSearchParams({ status, page: String(page), pageSize: String(pageSize) });
      if (search.trim()) query.set("search", search.trim());
      return request(clientPath() + "?" + query.toString(), { signal });
    },
    get(clientId, { signal } = {}) {
      return request(clientPath(clientId), { signal });
    },
    create(data, { signal } = {}) {
      return request(clientPath(), { method: "POST", body: data, signal });
    },
    update(clientId, data, { signal } = {}) {
      return request(clientPath(clientId), { method: "PUT", body: data, signal });
    },
    archive(clientId, { signal } = {}) {
      return request(clientPath(clientId) + "/archive", { method: "POST", signal });
    },
    restore(clientId, { signal } = {}) {
      return request(clientPath(clientId) + "/restore", { method: "POST", signal });
    },
    contacts: {
      list(clientId, { signal } = {}) {
        return request(clientPath(clientId) + "/contacts", { signal });
      },
      create(clientId, data, { signal } = {}) {
        return request(clientPath(clientId) + "/contacts", { method: "POST", body: data, signal });
      },
      update(clientId, contactId, data, { signal } = {}) {
        return request(clientPath(clientId) + "/contacts/" + encodeURIComponent(contactId), {
          method: "PUT", body: data, signal
        });
      },
      remove(clientId, contactId, { signal } = {}) {
        return request(clientPath(clientId) + "/contacts/" + encodeURIComponent(contactId), {
          method: "DELETE", signal
        });
      }
    },
    activity(clientId, { page = 1, pageSize = 20, signal } = {}) {
      const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
      return request(clientPath(clientId) + "/activity?" + query.toString(), { signal });
    },
    invitations: {
      create(clientId, email, { signal } = {}) {
        return request(clientPath(clientId) + "/invitations", { method: "POST", body: { email }, signal });
      },
      revoke(clientId, invitationId, { signal } = {}) {
        return request(clientPath(clientId) + "/invitations/" + encodeURIComponent(invitationId), { method: "DELETE", signal });
      },
      get(token, { signal } = {}) {
        return requestGlobal("/client-invitations/" + encodeURIComponent(token), { allowAnonymous: true, signal });
      },
      accept(token, { signal } = {}) {
        return requestGlobal("/client-invitations/accept", { method: "POST", body: { token }, signal });
      },
      decline(token, { signal } = {}) {
        return requestGlobal("/client-invitations/decline", { method: "POST", body: { token }, signal });
      }
    },
    users: {
      list(clientId, { signal } = {}) {
        return request(clientPath(clientId) + "/users", { signal });
      },
      revoke(clientId, userId, { signal } = {}) {
        return request(clientPath(clientId) + "/users/" + encodeURIComponent(userId), { method: "DELETE", signal });
      }
    },
    projectAccess: {
      list(clientId, { signal } = {}) {
        return request(clientPath(clientId) + "/projects/access", { signal });
      },
      grant(clientId, projectId, { signal } = {}) {
        return request(clientPath(clientId) + "/projects/" + encodeURIComponent(projectId) + "/access", { method: "POST", signal });
      },
      revoke(clientId, projectId, { signal } = {}) {
        return request(clientPath(clientId) + "/projects/" + encodeURIComponent(projectId) + "/access", { method: "DELETE", signal });
      }
    },
    deliverables: {
      list(clientId, { page = 1, pageSize = 20, signal } = {}) {
        const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
        return request(clientPath(clientId) + "/deliverables?" + query.toString(), { signal });
      },
      create(clientId, data, { signal } = {}) {
        return request(clientPath(clientId) + "/deliverables", { method: "POST", body: data, signal });
      },
      get(deliverableId, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId), { signal });
      },
      update(deliverableId, data, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId), { method: "PUT", body: data, signal });
      },
      uploadVersion(deliverableId, file, { signal } = {}) {
        const form = new FormData();
        form.append("file", file);
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/versions", {
          method: "POST", rawBody: form, signal
        });
      },
      versions(deliverableId, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/versions", { signal });
      },
      downloadVersion(deliverableId, versionId, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/versions/" +
          encodeURIComponent(versionId) + "/download", { responseType: "blob", signal });
      },
      submit(deliverableId, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/submit", { method: "POST", signal });
      },
      publish(deliverableId, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/publish", { method: "POST", signal });
      },
      changeRequests(deliverableId, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/change-requests", { signal });
      },
      updateChangeRequest(deliverableId, changeRequestId, status, { signal } = {}) {
        return request("/deliverables/" + encodeURIComponent(deliverableId) + "/change-requests/" +
          encodeURIComponent(changeRequestId) + "/status", { method: "PATCH", body: { status }, signal });
      }
    }
  };

  const clientPortal = {
    clients: {
      list({ signal } = {}) {
        return requestGlobal("/client-portal/clients", { signal });
      }
    },
    projects: {
      list(clientId, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects", { signal });
      },
      get(clientId, projectId, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects/" +
          encodeURIComponent(projectId), { signal });
      }
    },
    activity(clientId, { page = 1, pageSize = 20, signal } = {}) {
      const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
      return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/activity?" + query.toString(), { signal });
    },
    deliverables: {
      list(clientId, projectId, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects/" +
          encodeURIComponent(projectId) + "/deliverables", { signal });
      },
      get(clientId, projectId, deliverableId, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects/" +
          encodeURIComponent(projectId) + "/deliverables/" + encodeURIComponent(deliverableId), { signal });
      },
      downloadVersion(clientId, projectId, deliverableId, versionId, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects/" +
          encodeURIComponent(projectId) + "/deliverables/" + encodeURIComponent(deliverableId) +
          "/versions/" + encodeURIComponent(versionId) + "/download", { responseType: "blob", signal });
      },
      changeRequests(clientId, projectId, deliverableId, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects/" +
          encodeURIComponent(projectId) + "/deliverables/" + encodeURIComponent(deliverableId) +
          "/change-requests", { signal });
      },
      review(clientId, projectId, deliverableId, data, { signal } = {}) {
        return requestGlobal("/client-portal/clients/" + encodeURIComponent(clientId) + "/projects/" +
          encodeURIComponent(projectId) + "/deliverables/" + encodeURIComponent(deliverableId) +
          "/reviews", { method: "POST", body: data, signal });
      }
    }
  };

  const projects = {
    list({ signal } = {}) {
      return request("/projects", { signal });
    }
  };

  root.TaskFlowClientsApi = Object.freeze({ configure, clients, projects, clientPortal, ApiError });
})(window);
