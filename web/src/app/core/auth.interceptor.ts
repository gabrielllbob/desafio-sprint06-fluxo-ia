import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthStore } from './auth.store';

const API_PREFIX = '/api/';
const SESSION_PREFIX = '/api/session/';

/** Anexa o JWT (somente rotas relativas /api, exceto emissão de sessão) e encerra a sessão em 401. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthStore);
  const protectedRoute = req.url.startsWith(API_PREFIX) && !req.url.startsWith(SESSION_PREFIX);
  const token = auth.token();

  const outgoing =
    protectedRoute && token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(outgoing).pipe(
    catchError((error: unknown) => {
      if (protectedRoute && error instanceof HttpErrorResponse && error.status === 401) auth.expire();
      return throwError(() => error);
    }),
  );
};
