import { Routes } from '@angular/router';
import { redirectSignedIn, requireSession } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in | DigitalHub Rooms',
    canActivate: [redirectSignedIn],
    loadComponent: () => import('./features/auth/login/login').then((view) => view.Login),
  },
  {
    path: 'rooms',
    canActivateChild: [requireSession],
    loadComponent: () => import('./core/layout/workspace-layout').then((view) => view.WorkspaceLayout),
    children: [
      {
        path: '',
        title: 'Meeting rooms | DigitalHub Rooms',
        loadComponent: () => import('./features/rooms/rooms-list/rooms-list').then((view) => view.RoomsList),
      },
      {
        path: ':id/schedule',
        title: 'Room schedule | DigitalHub Rooms',
        loadComponent: () => import('./features/bookings/room-schedule/room-schedule').then((view) => view.RoomSchedule),
      },
    ],
  },
  { path: '', pathMatch: 'full', redirectTo: 'rooms' },
  { path: '**', redirectTo: 'rooms' },
];
