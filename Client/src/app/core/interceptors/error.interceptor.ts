import { HttpErrorResponse, HttpInterceptorFn } from "@angular/common/http";
import { inject } from "@angular/core";
import { Router } from "@angular/router";
import { catchError, throwError } from "rxjs";
import { AuthService } from "../services/auth.service";
import { environment } from "../../../environments/environment";

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      const isClaimsLabApi = request.url.startsWith(`${environment.apiUrl}/`);
      const isLoginRequest = request.url === `${environment.apiUrl}/auth/login`;
      
      if (isClaimsLabApi && !isLoginRequest && error.status === 401) {
        auth.logout();
        void router.navigate(["/login"]);
      }

      return throwError(() => error);
    })
  );
};
