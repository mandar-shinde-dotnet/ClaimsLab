export type UserRole = "Provider" | "Reviewer" | "Admin";

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  userId: string;
  fullName: string;
  email: string;
  role: UserRole;
  accessToken: string;
  expiresAtUtc: string;
}

export interface UserResponse {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
}
