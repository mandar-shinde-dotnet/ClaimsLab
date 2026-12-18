import { Component, DestroyRef, inject, OnInit, signal } from "@angular/core";
import { CurrencyPipe, DatePipe } from "@angular/common";
import { ActivatedRoute, RouterLink } from "@angular/router";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { finalize } from "rxjs";
import { ClaimsService } from "../../../core/services/claims.service";
import { ClaimResponse } from "../../../core/models/claim.models";
import { getApiErrorMessage } from "../../../shared/utils/api-error";

@Component({
  selector: "app-claim-review",
  standalone: true,
  imports: [RouterLink, CurrencyPipe, DatePipe],
  templateUrl: "./claim-review.component.html",
})
export class ClaimReviewComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly claimsService = inject(ClaimsService);
  private readonly destroyRef = inject(DestroyRef);
  readonly claim = signal<ClaimResponse | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly errorMessage = signal("");
  readonly successMessage = signal("");
  private claimId = "";

  ngOnInit(): void {
    this.claimId = this.route.snapshot.paramMap.get("id") ?? "";

    if (!this.claimId) {
      this.errorMessage.set("Claim identifier is missing.");
      return;
    }

    this.loadClaim();
  }

  loadClaim(): void {
    if (this.loading() || this.saving()) {
      return;
    }

    this.loading.set(true);
    this.errorMessage.set("");
    this.successMessage.set("");
    this.claim.set(null);
    this.claimsService.getClaim(this.claimId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.loading.set(false);
        })
      )
      .subscribe({
        next: (response) => {
          this.claim.set(response);
        },
        error: (error) => {
          this.errorMessage.set(getApiErrorMessage(error));
        },
      });
  }

  decide(approve: boolean): void {
    const claim = this.claim();

    if (!claim || claim.status !== "Pending" || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.errorMessage.set("");
    this.successMessage.set("");

    this.claimsService.decideClaim(
        claim.id,
        {
          approve,
          version: claim.version,
        }
      )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.saving.set(false);
        })
      )
      .subscribe({
        next: (response) => {
          this.claim.set(response);
          this.successMessage.set(`Claim successfully ${response.status.toLowerCase()}.`);
        },
        error: (error) => {
          if (error.status === 409) {
            this.claim.set(null);
            this.errorMessage.set("This claim has changed. Refresh before reviewing it again.");
            return;
          }
          this.errorMessage.set(getApiErrorMessage(error));
        },
      });
  }
}
