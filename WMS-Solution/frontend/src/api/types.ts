export type ItemType = 1 | 2; // 1 = Consumable, 2 = Asset
export type AssetState = 1 | 2 | 3 | 4 | 5; // InStock, Assigned, Returned, Lost, Disposed
export type ApprovalStatus = 1 | 2 | 3 | 4 | 5;

export interface UserProfile {
  userId: string;
  companyId: string;
  employeeId: string;
  fullName: string;
  mobileNumber?: string;
  email?: string;
  roles: string[];
}

export interface AuthTokenResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface RequestOtpResponse {
  challenge: string;
  maskedDestination: string;
  expiresInSeconds: number;
  devCode?: string | null;
}

export interface Paged<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface Item {
  id: string;
  sku: string;
  name: string;
  description?: string;
  itemType: ItemType;
  unit: string;
  reorderPoint: number;
  minimumStock: number;
  barcode?: string;
  qrCodePayload?: string;
  isActive: boolean;
  totalStock: number;
  isBelowReorder: boolean;
}

export interface Warehouse { id: string; name: string; code: string; buildingId?: string; isActive: boolean; }
export interface Employee { id: string; employeeCode: string; firstName: string; lastName: string; fullName: string; mobileNumber?: string; email?: string; isActive: boolean; }

export interface AssetInstance {
  id: string; itemId: string; itemName: string; serialNumber: string; assetTag: string;
  barcode: string; qrCodePayload: string; state: AssetState;
  warehouseId?: string; warehouseName?: string; assignedEmployeeId?: string; assignedEmployeeName?: string; assignedAtUtc?: string;
}

export interface StockLevel { itemId: string; itemName: string; warehouseId: string; warehouseName: string; quantity: number; }
export interface LowStockAlert { itemId: string; sku: string; itemName: string; totalStock: number; reorderPoint: number; minimumStock: number; }

export interface ApprovalAction { id: string; actorUserId: string; actionType: number; comment?: string; actionAtUtc: string; }
export interface ApprovalRequest {
  id: string; requestNumber: string; type: number; status: ApprovalStatus;
  requestedByUserId: string; approverUserId?: string; itemId?: string; warehouseId?: string;
  quantity?: number; assetInstanceId?: string; targetEmployeeId?: string; justification?: string;
  createdAtUtc: string; decidedAtUtc?: string; executedAtUtc?: string; actions: ApprovalAction[];
}

export interface DashboardSummary {
  itemCount: number; assetCount: number; assignedAssetCount: number;
  warehouseCount: number; employeeCount: number; pendingApprovals: number; lowStockCount: number;
}
