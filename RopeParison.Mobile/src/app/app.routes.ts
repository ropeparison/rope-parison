import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Ropes · RopeParison',
    loadComponent: () => import('./pages/rope-list').then((m) => m.RopeList),
  },
  {
    path: 'rope/:id',
    title: 'Rope · RopeParison',
    loadComponent: () => import('./pages/rope-detail').then((m) => m.RopeDetail),
  },
  {
    path: 'rope/:id/edit',
    title: 'Suggest an edit · RopeParison',
    loadComponent: () => import('./pages/rope-form').then((m) => m.RopeForm),
  },
  {
    path: 'add',
    title: 'Add a rope · RopeParison',
    loadComponent: () => import('./pages/rope-form').then((m) => m.RopeForm),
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
