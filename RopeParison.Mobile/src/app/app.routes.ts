import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Ropes · RopeParison',
    loadComponent: () => import('./pages/rope-list').then((m) => m.RopeList),
  },
  {
    path: 'ropes/:id',
    title: 'Rope · RopeParison',
    loadComponent: () => import('./pages/rope-detail').then((m) => m.RopeDetail),
  },
  {
    path: 'compare',
    title: 'Compare · RopeParison',
    loadComponent: () => import('./pages/compare').then((m) => m.Compare),
  },
  {
    path: 'chart',
    title: 'Chart · RopeParison',
    loadComponent: () => import('./pages/chart').then((m) => m.Chart),
  },
  { path: '**', redirectTo: '' },
];
