import { Injectable, inject } from "@angular/core";
import { HttpClient, HttpParams } from "@angular/common/http";
import { Observable } from "rxjs";
import { ClaimResponse, ClaimQuery, CreateClaimRequest, DecideClaimRequest, PagedResponse, ClaimStatistics, } from "../models/claim.models";
import { environment } from "../../../environments/environment";

@Injectable({
  providedIn: "root",
})
export class ClaimsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/claims`;

  getClaims(query: ClaimQuery): Observable<PagedResponse<ClaimResponse>> {
    let params = new HttpParams()
      .set("page", query.page)
      .set("pageSize", query.pageSize);

    if (query.status) {
      params = params.set("status", query.status);
    }

    if (query.search) {
      params = params.set("search", query.search);
    }

    return this.http.get<PagedResponse<ClaimResponse>>(this.apiUrl, { params });
  }

  getClaim(id: string): Observable<ClaimResponse> {
    return this.http.get<ClaimResponse>(
      `${this.apiUrl}/${encodeURIComponent(id)}`
    );
  }

  createClaim(request: CreateClaimRequest): Observable<ClaimResponse> {
    return this.http.post<ClaimResponse>(this.apiUrl, request);
  }

  decideClaim(id: string, request: DecideClaimRequest): Observable<ClaimResponse> {
    return this.http.post<ClaimResponse>(
      `${this.apiUrl}/${encodeURIComponent(id)}/decision`,
      request
    );
  }

  getStatistics(): Observable<ClaimStatistics> {
    return this.http.get<ClaimStatistics>(`${this.apiUrl}/statistics`);
  }
}
