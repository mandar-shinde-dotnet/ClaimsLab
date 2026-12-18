import { Injectable, computed, inject, signal } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { Observable, tap } from "rxjs";
import { AuthResponse, LoginRequest, RegisterRequest, UserResponse, } from "../models/auth.models";
import { environment } from "../../../environments/environment";

@Injectable({
  providedIn: "root",
})

export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/auth`;
  private readonly authState = signal<AuthResponse | null>(null);
  private expiryTimer: ReturnType<typeof setTimeout> | undefined;
  readonly currentUser = this.authState.asReadonly();
  readonly isAuthenticated = computed(() => this.authState() !== null);
  readonly role = computed(() => this.authState()?.role ?? null);

  readonly canSubmitClaims = computed(() => {
    const role = this.role();
    return role === "Provider" || role === "Admin";
  });

  readonly canReviewClaims = computed(() => {
    const role = this.role();
    return role === "Reviewer" || role === "Admin";
  });

  register(request: RegisterRequest): Observable<UserResponse> {
    return this.http.post<UserResponse>(`${this.apiUrl}/register`, request);
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, request).pipe(
      tap((response) => {
        this.setSession(response);
      })
    );
  }

  getAccessToken(): string | null {
    const session = this.authState();
    if (!session) {
      return null;
    }

    const expiresAt = Date.parse(session.expiresAtUtc);
    if (!Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      this.logout();
      return null;
    }

    return session.accessToken;
  }

  logout(): void {
    if (this.expiryTimer !== undefined) {
      clearTimeout(this.expiryTimer);
      this.expiryTimer = undefined;
    }
    this.authState.set(null);
  }

  private setSession(response: AuthResponse): void {
    this.logout();
    const expiresAt = Date.parse(response.expiresAtUtc);
    const remainingTime = expiresAt - Date.now();
    if (!Number.isFinite(remainingTime) || remainingTime <= 0) {
      return;
    }

    this.authState.set(response);
    this.expiryTimer = setTimeout(() => this.logout(), remainingTime);
  }
}
