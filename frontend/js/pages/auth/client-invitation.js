(function () {
  "use strict";

  const api = window.TaskFlowClientsApi;
  const token = new URLSearchParams(window.location.search).get("token");
  const state = document.getElementById("invite-state");
  const alertBox = document.getElementById("invite-state-alert");
  const title = alertBox.querySelector("[data-alert-title]");
  const message = alertBox.querySelector("[data-alert-message]");
  const actions = document.getElementById("invite-actions");
  const stateActions = document.getElementById("invite-state-actions");
  const acceptButton = document.getElementById("invite-accept");
  const declineButton = document.getElementById("invite-decline");

  function setField(name, value) {
    const field = document.querySelector('[data-field="' + name + '"]');
    if (field) field.textContent = value || "—";
  }

  function showState(heading, detail, success = false) {
    state.hidden = false;
    alertBox.hidden = false;
    alertBox.className = success ? "tf-alert tf-alert--success" : "tf-alert tf-alert--warning";
    title.textContent = heading;
    message.textContent = detail;
  }

  function setBusy(busy) {
    acceptButton.disabled = busy;
    declineButton.disabled = busy;
  }

  function showSignInLink() {
    stateActions.replaceChildren();
    const link = document.createElement("a");
    link.className = "tf-button tf-button--primary";
    link.href = "login.html?returnUrl=" + encodeURIComponent(window.location.pathname + window.location.search);
    link.textContent = "Go to Sign In";
    stateActions.append(link);
  }

  async function init() {
    if (!token) {
      actions.hidden = true;
      showState("Invitation link is incomplete", "Open the full invitation link from the email you received.");
      return;
    }

    const configuredBaseUrl = document.querySelector('meta[name="taskflow-api-base-url"]')?.content?.trim()
      || window.TASKFLOW_API_BASE_URL;
    if (!configuredBaseUrl) {
      actions.hidden = true;
      showState("Invitation service is not configured", "The application administrator must configure the TaskFlow API base URL before this invitation can be opened.");
      return;
    }

    try {
      api.configure({
        baseUrl: configuredBaseUrl,
        getAccessToken: () => window.TaskFlowIdentity?.getAccessToken?.() ?? null
      });
      const invitation = await api.clients.invitations.get(token);
      setField("organizationName", invitation.clientName);
      setField("projectName", "Shared client portal");
      setField("projectSummary", "Only projects explicitly shared with this client will be visible.");
      setField("teamName", "TaskFlow");
      setField("duration", "Expires " + new Date(invitation.expiresAtUtc).toLocaleString());
      setField("invitedEmail", invitation.email);
      showState("Invitation ready", "This invitation was sent to " + invitation.email +
        ". Sign in with that verified email address to accept it.", true);
    } catch (error) {
      actions.hidden = true;
      showState("Invitation is invalid or expired", error.message || "Ask the workspace team to send a new invitation.");
      return;
    }

    acceptButton.addEventListener("click", async () => {
      setBusy(true);
      try {
        await api.clients.invitations.accept(token);
        actions.hidden = true;
        showState("Invitation accepted", "Your client account is now linked. You can open the client portal after signing in.", true);
      } catch (error) {
        setBusy(false);
        showState(error.status === 401 ? "Sign in required" : "Invitation could not be accepted",
          error.status === 401
            ? "Sign in with the verified email address that received this invitation, then return to this link."
            : (error.message || "Please retry or ask the sender for a new invitation."));
        if (error.status === 401) showSignInLink();
      }
    });

    declineButton.addEventListener("click", async () => {
      setBusy(true);
      try {
        await api.clients.invitations.decline(token);
        actions.hidden = true;
        showState("Invitation declined", "This invitation has been revoked. The sender can issue a new one if needed.", true);
      } catch (error) {
        setBusy(false);
        showState(error.status === 401 ? "Sign in required" : "Invitation could not be declined",
          error.status === 401
            ? "Sign in with the verified email address that received this invitation, then return to this link."
            : (error.message || "Please retry."));
        if (error.status === 401) showSignInLink();
      }
    });
  }

  init();
})();
