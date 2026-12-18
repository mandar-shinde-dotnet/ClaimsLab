export type ClaimStatus = "Pending" | "Approved" | "Rejected";

export interface ClaimResponse {
  id: string;
  reference: string;
  amount: number;
  status: ClaimStatus;
  version: string;
  submittedByUserId: string | null;
  createdAtUtc: string;
}

export interface CreateClaimRequest {
  reference: string;
  amount: number;
}

export interface DecideClaimRequest {
  approve: boolean;
  version: string;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ClaimQuery {
  page: number;
  pageSize: number;
  status?: string;
  search?: string;
}

export interface ClaimStatistics {
  totalClaims: number;
  pendingClaims: number;
  approvedClaims: number;
  rejectedClaims: number;
  totalAmount: number;
}