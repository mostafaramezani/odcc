#!/usr/bin/env bash
# End-to-end system test against a running API (default http://localhost:5080).
# Exercises: OTP login -> create item -> receive -> issue -> create asset -> assign
#            -> transfer -> approval workflow execution.
set -euo pipefail
BASE="${1:-http://localhost:5080}"
J() { python3 -c "import sys,json;print(json.load(sys.stdin)$1)"; }

echo "== 1. Request OTP (admin EMP-0001) =="
OTP=$(curl -s -X POST "$BASE/api/auth/request-otp" -H 'Content-Type: application/json' -d '{"identifier":"EMP-0001"}')
CHALLENGE=$(echo "$OTP" | J "['challenge']")
CODE=$(echo "$OTP" | J "['devCode']")
echo "challenge=$CHALLENGE code=$CODE"

echo "== 2. Verify OTP -> JWT =="
AUTH=$(curl -s -X POST "$BASE/api/auth/verify-otp" -H 'Content-Type: application/json' \
  -d "{\"challenge\":\"$CHALLENGE\",\"code\":\"$CODE\"}")
TOKEN=$(echo "$AUTH" | J "['accessToken']")
AUTHH="Authorization: Bearer $TOKEN"
echo "token acquired"

echo "== 3. List warehouses =="
WH=$(curl -s "$BASE/api/org/warehouses" -H "$AUTHH")
WID=$(echo "$WH" | J "[0]['id']")
WID2=$(echo "$WH" | J "[1]['id']")
echo "warehouse=$WID"

echo "== 4. Create item =="
ITEM=$(curl -s -X POST "$BASE/api/items" -H "$AUTHH" -H 'Content-Type: application/json' \
  -d '{"sku":"E2E-1","name":"Test Item","itemType":1,"unit":"EA","reorderPoint":10,"minimumStock":5}')
IID=$(echo "$ITEM" | J "['id']")
echo "item=$IID"

echo "== 5. Receive 100 =="
curl -s -X POST "$BASE/api/inventory/receive" -H "$AUTHH" -H 'Content-Type: application/json' \
  -d "{\"itemId\":\"$IID\",\"warehouseId\":\"$WID\",\"quantity\":100}" > /dev/null
echo "== 6. Issue 30 =="
curl -s -X POST "$BASE/api/inventory/issue" -H "$AUTHH" -H 'Content-Type: application/json' \
  -d "{\"itemId\":\"$IID\",\"warehouseId\":\"$WID\",\"quantity\":30}" > /dev/null
echo "== 7. Transfer 20 to second warehouse =="
curl -s -X POST "$BASE/api/inventory/transfer" -H "$AUTHH" -H 'Content-Type: application/json' \
  -d "{\"itemId\":\"$IID\",\"fromWarehouseId\":\"$WID\",\"toWarehouseId\":\"$WID2\",\"quantity\":20}" > /dev/null

echo "== 8. Approval workflow: request issue of 10, then approve =="
REQ=$(curl -s -X POST "$BASE/api/approvals/issue-request" -H "$AUTHH" -H 'Content-Type: application/json' \
  -d "{\"itemId\":\"$IID\",\"warehouseId\":\"$WID\",\"quantity\":10,\"justification\":\"e2e\"}")
RID=$(echo "$REQ" | J "['id']")
curl -s -X POST "$BASE/api/approvals/$RID/approve" -H "$AUTHH" -H 'Content-Type: application/json' -d '{"comment":"ok"}' \
  | J "['status']" | xargs echo "approval status (4=Executed):"

echo "== 9. Final stock levels =="
curl -s "$BASE/api/inventory/stock-levels" -H "$AUTHH"
echo
echo "System test completed."
