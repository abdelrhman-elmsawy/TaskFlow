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
    if (typeof options.getWorkspaceId !== "function") {
      throw new TypeError("An authenticated workspace provider is required.");
    }

    configuration = {
      baseUrl: options.baseUrl.replace(/\\/+$/, ""),
      getAccessToken: options.getAccessToken,
      getWorkspaceId: options.getWorkspaceId,
      fetch: options.fetch || root.fetch.bind(root)
    };
  }

  function requireConfiguration() {
    if (!configuration) {
      throw new ApiError("Clients are unavailable until the real identity and API configuration is connected.", 0);
    }
    return configuration;
  }

  async function request(path, options = {}) {
    const config = requireConfiguration();
    const token = await config.getAccessToken();
    const workspaceId = await config.getWorkspaceId();
    if (typeof token !== "string" || !token.trim()) {
      throw new ApiError("Your session is not authenticated. Sign in again to continue.", 401);
    }
    if (typeof workspaceId !== "string" || !/^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(workspaceId)) {
      throw new ApiError("No valid workspace is selected for this session.", 400);
    }

    const response = await config.fetch(
      config.baseUrl + "/api/v1/workspaces/" + encodeURIComponent(workspaceId) + path,
      {
        method: options.method || "GET",
        headers: {
          Accept: "application/json",
          Authorization: "Bearer " + token,
          ...(options.body === undefined ? {} : { "Content-Type": "application/json" }),
          ...options.headers
        },
        ...(options.body === undefined ? {} : { body: JSON.stringify(options.body) }),
        signal: options.signal
      }
    );

    if (response.status === 204) return null;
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
    }
  };

  root.TaskFlowClientsApi = Object.freeze({ configure, clients, ApiError });
})(window);
