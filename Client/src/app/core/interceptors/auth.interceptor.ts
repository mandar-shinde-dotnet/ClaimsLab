import { HttpInterceptorFn } from "@angular/common/http";
import { inject } from "@angular/core";
import { AuthService } from "../services/auth.service";
import { environment } from "../../../environments/environment";

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const isClaimsLabApi = request.url.startsWith(`${environment.apiUrl}/`);

  if (!isClaimsLabApi) {
    return next(request);
  }

  const isPublicAuthEndpoint =
    request.url === `${environment.apiUrl}/auth/login` ||
    request.url === `${environment.apiUrl}/auth/register`;

  if (isPublicAuthEndpoint) {
    return next(request);
  }

  const token = auth.getAccessToken();

  if (!token) {
    return next(request);
  }

  const authenticatedRequest = request.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`,
    },
  });

  return next(authenticatedRequest);
};
