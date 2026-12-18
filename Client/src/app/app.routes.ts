import { Routes } from "@angular/router";
import { authGuard } from "./core/guards/auth.guard";
import { roleGuard } from "./core/guards/role.guard";

export const routes: Routes = [
  { path: "", redirectTo: "claims", pathMatch: "full", },
  { path: "login", loadComponent: () => import("./features/auth/login/login.component").then((m) => m.LoginComponent),},
  { path: "register", loadComponent: () => import("./features/auth/register/register.component").then((m) => m.RegisterComponent),},
  { path: "claims/new", canActivate: [authGuard, roleGuard(["Provider", "Admin"])],
    loadComponent: () => import("./features/claims/claim-create/claim-create.component").then((m) => m.ClaimCreateComponent),
  },
  { path: "claims/:id/review",
    canActivate: [authGuard, roleGuard(["Reviewer", "Admin"])],
    loadComponent: () => import("./features/claims/claim-review/claim-review.component").then((m) => m.ClaimReviewComponent),
  },
  { path: "claims", canActivate: [authGuard], 
    loadComponent: () => import("./features/claims/claim-list/claim-list.component").then((m) => m.ClaimListComponent),
  },
  { path: "**", redirectTo: "claims",},
];
