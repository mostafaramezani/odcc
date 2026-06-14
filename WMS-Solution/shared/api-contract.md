# WMS API Contract (shared)

Base URL: `/api` · Auth: `Authorization: Bearer <JWT>` (except auth + health endpoints).

## Auth (OTP only)
| Method | Path | Body | Notes |
|---|---|---|---|
| POST | `/auth/request-otp` | `{ identifier }` | identifier = employee code or mobile. Returns `{ challenge, maskedDestination, expiresInSeconds, devCode }`. `devCode` is only present when `Auth:ReturnOtpInResponse=true`. |
| POST | `/auth/verify-otp` | `{ challenge, code }` | Returns `{ accessToken, expiresAtUtc, user }`. |
| GET | `/auth/me` | — | Current user profile. |

## Items
`GET /items?search&page&pageSize` · `GET /items/{id}` · `POST /items` · `PUT /items/{id}` · `GET /items/{id}/qrcode`

## Inventory
`POST /inventory/receive` · `POST /inventory/issue` · `POST /inventory/transfer` · `POST /inventory/adjust`
`GET /inventory/stock-levels?warehouseId` · `GET /inventory/low-stock` · `GET /inventory/transactions?itemId&page&pageSize`

## Assets
`GET /assets?search&state&page&pageSize` · `GET /assets/{id}` · `POST /assets`
`POST /assets/assign` · `POST /assets/return` · `POST /assets/change-state` · `GET /assets/{id}/qrcode`

## Approvals
`GET /approvals?status&page&pageSize` · `GET /approvals/{id}`
`POST /approvals/issue-request` · `POST /approvals/asset-assignment-request`
`POST /approvals/{id}/approve` · `POST /approvals/{id}/reject`

## Organization
`GET|POST /org/buildings` · `/org/departments` · `/org/sections` · `/org/warehouses` · `/org/employees` · `GET /org/dashboard`

## Enums
- ItemType: 1=Consumable, 2=Asset
- AssetLifecycleState: 1=InStock, 2=Assigned, 3=Returned, 4=Lost, 5=Disposed
- ApprovalStatus: 1=Pending, 2=Approved, 3=Rejected, 4=Executed, 5=Cancelled
- ApprovalRequestType: 1=InventoryIssue, 2=AssetAssignment
- NotificationChannel: 1=Sms, 2=Email

## RBAC
- **Admin**: full access (incl. adjustments, org management, state changes).
- **Approver**: approve/reject requests.
- **Operator**: items, inventory moves, asset create/assign/return.
- **Viewer**: read-only.
