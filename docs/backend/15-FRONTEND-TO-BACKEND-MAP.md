# 15 — Frontend Screen → Backend Module Traceability

These screen names were read from `TaskFlow/docs/<Owner>_TaskFlow_Frontend_Package/01-UI-Design-Prompts/` in the uploaded project, not inferred from UI screenshots. A screen is a requirement source; it does not prove a working API.

| Frontend owner | UI screen reference | Backend module owner / candidate |
|---|---|---|
| Ahmed | `workspaces-list` | `Workspaces` |
| Ahmed | `workspace-overview` | `Workspaces` |
| Ahmed | `create-workspace` | `Workspaces` |
| Ahmed | `workspace-settings` | `Workspaces` |
| Ahmed | `workspace-members` | `Workspaces` |
| Ahmed | `workspace-invitations` | `Workspaces` |
| Ahmed | `projects-list` | `Projects` |
| Ahmed | `create-project` | `Projects` |
| Ahmed | `project-overview` | `Projects` |
| Ahmed | `edit-project` | `Projects` |
| Ahmed | `project-settings` | `Projects` |
| Ahmed | `project-members` | `Projects` |
| Ahmed | `project-templates` | `Projects` |
| Ahmed | `archived-projects` | `Projects` |
| Alaa | `all-tasks` | `Tasks` |
| Alaa | `my-tasks` | `Tasks` |
| Alaa | `task-details` | `Tasks` |
| Alaa | `create-task` | `Tasks` |
| Alaa | `edit-task` | `Tasks` |
| Alaa | `kanban-board` | `Kanban` |
| Alaa | `board-settings` | `Kanban` |
| Alaa | `task-checklists` | `Tasks` |
| Alaa | `task-comments` | `Tasks` |
| Alaa | `task-attachments` | `Tasks` |
| Alaa | `task-activity` | `Tasks` |
| Alaa | `task-templates` | `Tasks` |
| Alaa | `archived-tasks` | `Tasks` |
| Ahd | `time-tracking-dashboard` | `TimeTracking` |
| Ahd | `active-timer` | `TimeTracking` |
| Ahd | `time-entries` | `TimeTracking` |
| Ahd | `manual-time-entry` | `TimeTracking` |
| Ahd | `timesheets` | `TimeTracking` |
| Ahd | `calendar` | `Calendar` |
| Ahd | `create-calendar-event` | `Calendar` |
| Ahd | `gantt-chart` | `Gantt` |
| Ahd | `milestones` | `Gantt` |
| Ahd | `task-dependencies` | `Gantt` |
| Ahd | `reports-overview` | `Reports` |
| Ahd | `project-progress-report` | `Reports` |
| Ahd | `time-tracking-report` | `Reports` |
| Ahd | `team-workload-report` | `Reports` |
| Ahd | `productivity-report` | `Reports` |
| Eman | `clients-list` | `Clients` |
| Eman | `add-client` | `Clients` |
| Eman | `client-details` | `Clients` |
| Eman | `edit-client` | `Clients` |
| Eman | `invite-client` | `Clients` |
| Eman | `client-portal-dashboard` | `ClientPortal` |
| Eman | `client-project-overview` | `ClientPortal` |
| Eman | `client-milestones` | `ClientPortal` |
| Eman | `deliverables-list` | `Deliverables` |
| Eman | `deliverable-details` | `Deliverables` |
| Eman | `submit-deliverable` | `Deliverables` |
| Eman | `deliverable-versions` | `Deliverables` |
| Eman | `deliverable-review` | `Deliverables` |
| Eman | `change-requests` | `Deliverables` |
| Eman | `change-request-details` | `Deliverables` |
| Eman | `client-activity` | `ClientPortal` |

## Shared UI
Mostafa owns the auth, onboarding, account, security, dashboard shell, public landing, notifications and global search contracts; exact screen list should be reconciled against `TaskFlow/docs/` and frontend routes during integration.

## Scope note
The selected module is a suggested primary owner. Some screens (e.g. client milestone, time dashboard, project overview) combine read models from several modules. The frontend should call a documented orchestrating endpoint or multiple authorized APIs, rather than reach directly into another module database abstraction.
