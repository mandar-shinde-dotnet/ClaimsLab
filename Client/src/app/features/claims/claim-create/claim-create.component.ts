import { Component, inject, signal } from "@angular/core";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { Router, RouterLink } from "@angular/router";
import { finalize } from "rxjs";
import { ClaimsService } from "../../../core/services/claims.service";
import { getApiErrorMessage } from "../../../shared/utils/api-error";

@Component({
  selector: "app-claim-create",
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: "./claim-create.component.html",
})
export class ClaimCreateComponent {
  private readonly fb = inject(FormBuilder);
  private readonly claimsService = inject(ClaimsService);
  private readonly router = inject(Router);
  readonly loading = signal(false);
  readonly errorMessage = signal("");

  readonly form = this.fb.group({
    reference: this.fb.nonNullable.control("", [Validators.required, Validators.maxLength(50),]),
    amount: this.fb.control<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(999999999999.99), ]),
  });

  submit(): void {
    this.errorMessage.set("");

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    if (this.loading()) {
      return;
    }

    const values = this.form.getRawValue();

    if (values.amount === null) {
      return;
    }

    if (!values.reference.trim()) {
      this.errorMessage.set("Claim reference is required.");
      return;
    }

    const cents = values.amount * 100;
    if (Math.abs(cents - Math.round(cents)) > 0.001) {
      this.errorMessage.set("Amount must have at most two decimal places.");
      return;
    }

    this.loading.set(true);

    this.claimsService.createClaim({
        reference: values.reference.trim(),
        amount: values.amount,
      })
      .pipe(
        finalize(() => {
          this.loading.set(false);
        })
      )
      .subscribe({
        next: () => {
          void this.router.navigate(["/claims"]);
        },
        error: (error) => {
          this.errorMessage.set(getApiErrorMessage(error));
        },
      });
  }
}
