# Team / work sequencing

| Owner | Modules | Execution prompts | Frontend reference screens |
|---|---|---:|---:|
| مصطفى — قائد الفريق / Identity وShared Backend | Auth, Users, Notifications, Search, Dashboard, Public | 12 | 18 |
| أحمد رضا — Workspaces وProjects | Workspaces, Projects | 12 | 14 |
| آلاء عصام — Tasks وKanban | Tasks, Kanban | 12 | 13 |
| عهد عمار — Time Tracking وCalendar وGantt وReports | TimeTracking, Calendar, Gantt, Reports | 12 | 15 |
| إيمان محمد — Clients وDeliverables وClient Portal | Clients, Deliverables, ClientPortal | 12 | 16 |

## Merge protocol
1. Branch per module owner, based on latest main; no shared editing of Program.cs/DbContext without coordination.
2. Freeze GUID IDs, workspace/project access contracts, auth mode and error conventions in writing.
3. CI/actual local build and tests for each PR, with negative authorization tests.
4. Integration flows: register → workspace → project → task → timer/report → share with client → publish deliverable → review.
5. If time is constrained, trim scope; never skip authorization or abuse test coverage.
