import { inject } from '@angular/core';
import { CanActivateChildFn, CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from './auth.service';

export const requireSession: CanActivateChildFn = (_route, state) => {
  const router = inject(Router);
  const login = router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

  return inject(AuthService).checkSession().pipe(
    map((user) => user ? true : login),
    catchError(() => of(login)),
  );
};

export const redirectSignedIn: CanActivateFn = (route) => {
  const router = inject(Router);
  return inject(AuthService).checkSession().pipe(
    map((user) => user ? router.parseUrl(roomsReturnUrl(route.queryParamMap.get('returnUrl'))) : true),
    catchError(() => of(true)),
  );
};

export function roomsReturnUrl(url: string | null): string {
  return url && /^\/rooms(?:\/availability|\/\d+\/schedule)?(?:[?#].*)?$/.test(url) ? url : '/rooms';
}
