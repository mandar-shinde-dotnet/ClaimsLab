import { Component, effect, inject } from "@angular/core";
import { Router, RouterLink, RouterOutlet } from "@angular/router";
import { AuthService } from "./core/services/auth.service";

@Component({
  selector: "app-root",
  standalone: true,
  imports: [RouterOutlet, RouterLink],
  templateUrl: "./app.html",
})
export class App {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  constructor() {
    effect(() => {
      if (!this.auth.isAuthenticated() && this.router.url.startsWith("/claims")) {
        void this.router.navigate(["/login"]);
      }
    });
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigate(["/login"]);
  }
}
