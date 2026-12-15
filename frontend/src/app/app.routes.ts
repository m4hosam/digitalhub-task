import { Routes } from '@angular/router';
import { redirectSignedIn, requireSession } from './core/auth/auth.guard';
import type { MessageKey } from './core/i18n/en';

export const routes: Routes = [
  {
    path: 'login',
    title: 'signIn' satisfies MessageKey,
    canActivate: [redirectSignedIn],
    loadComponent: () => import('./features/auth/login/login').then((view) => view.Login),
  },
  {
    path: 'register',
    title: 'createAccount' satisfies MessageKey,
    canActivate: [redirectSignedIn],
    loadComponent: () => import('./features/auth/register/register').then((view) => view.Register),
  },
  {
    path: 'rooms',
    canActivateChild: [requireSession],
    loadComponent: () => import('./core/layout/workspace-layout').then((view) => view.WorkspaceLayout),
    children: [
      {
        path: '',
        title: 'meetingRooms' satisfies MessageKey,
        loadComponent: () => import('./features/rooms/rooms-list/rooms-list').then((view) => view.RoomsList),
      },
      {
        path: 'availability',
        title: 'findAvailableRooms' satisfies MessageKey,
        loadComponent: () => import('./features/rooms/room-availability/room-availability')
          .then((view) => view.RoomAvailability),
      },
      {
        path: ':id/schedule',
        title: 'roomSchedule' satisfies MessageKey,
        loadComponent: () => import('./features/bookings/room-schedule/room-schedule').then((view) => view.RoomSchedule),
      },
    ],
  },
  { path: '', pathMatch: 'full', redirectTo: 'rooms' },
  { path: '**', redirectTo: 'rooms' },
];
