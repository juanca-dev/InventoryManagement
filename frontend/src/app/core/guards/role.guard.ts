import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

// Usage in routes: canActivate: [roleGuard], data: { roles: ['Admin'] }
export const roleGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const allowedRoles: string[] = route.data?.['roles'] ?? [];
  const userRoles = authService.getRoles();

  const hasAccess = allowedRoles.length === 0 || allowedRoles.some(r => userRoles.includes(r));
  if (!hasAccess) {
    router.navigate(['/dashboard']);
    return false;
  }
  return true;
};
