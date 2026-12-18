import { Component, DestroyRef, inject, OnInit, signal } from "@angular/core";
import { CurrencyPipe, DatePipe } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { RouterLink } from "@angular/router";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { Subscription, finalize } from "rxjs";
import { ClaimsService } from "../../../core/services/claims.service";
import { AuthService } from "../../../core/services/auth.service";
import { ClaimResponse, ClaimStatistics } from "../../../core/models/claim.models";
import { getApiErrorMessage } from "../../../shared/utils/api-error";

@Component({
  selector: "app-claim-list",
  standalone: true,
  imports: [FormsModule, RouterLink, CurrencyPipe, DatePipe],
  templateUrl: "./claim-list.component.html",
})
export class ClaimListComponent implements OnInit {
  private readonly claimsService = inject(ClaimsService);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(AuthService);
  readonly claims = signal<ClaimResponse[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal("");
  readonly page = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);
  readonly statistics = signal<ClaimStatistics | null>(null);

  search = "";
  status = "";

  private request?: Subscription;

  ngOnInit(): void {
    this.loadClaims();
    this.loadStatistics();
  }

  loadClaims(): void {
    this.request?.unsubscribe();
    this.loading.set(true);
    this.errorMessage.set("");

    this.request = this.claimsService
      .getClaims({
        page: this.page(),
        pageSize: this.pageSize(),
        search: this.search.trim(),
        status: this.status,
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.loading.set(false);
        })
      )
      .subscribe({
        next: (response) => {
          this.claims.set(response.items);
          this.totalCount.set(response.totalCount);
          this.totalPages.set(response.totalPages);
        },
        error: (error) => {
          this.claims.set([]);
          this.totalCount.set(0);
          this.totalPages.set(0);
          this.errorMessage.set(getApiErrorMessage(error));
        },
      });
  }

  loadStatistics(): void {

  if (!this.auth.canReviewClaims()) {
    return;
  }

  this.claimsService.getStatistics().pipe(takeUntilDestroyed(this.destroyRef))
    .subscribe({
      next: result => {
        this.statistics.set(result);
      },
      error: () => {
        this.statistics.set(null);
      }
    });
}

  applyFilters(): void {
    this.page.set(1);
    this.loadClaims();
  }

  clearFilters(): void {
    this.search = "";
    this.status = "";
    this.page.set(1);
    this.loadClaims();
  }

  previousPage(): void {
    if (this.page() > 1) {
      this.page.update((value) => value - 1);
      this.loadClaims();
    }
  }

  nextPage(): void {
    if (this.page() < this.totalPages()) {
      this.page.update((value) => value + 1);
      this.loadClaims();
    }
  }
}
