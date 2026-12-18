import { HttpErrorResponse } from "@angular/common/http";

export function getApiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return "An unexpected error occurred.";
  }

  switch (error.status) {
    case 0:
      return "Unable to connect to the API.";

    case 400:
      return "Please verify the entered information.";

    case 401:
      return "Invalid credentials or expired session.";

    case 403:
      return "You do not have permission for this operation.";

    case 404:
      return "The requested record was not found.";

    case 409:
      return (
        error.error?.message ??
        error.error?.title ??
        "A conflict occurred. Refresh and try again."
      );

    case 429:
      return "Too many requests. Please wait and try again.";

    case 503:
      return "The service is temporarily unavailable.";

    default:
      return "An unexpected server error occurred.";
  }
}
