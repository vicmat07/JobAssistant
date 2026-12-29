import { Routes } from '@angular/router';
import { loggedInGuard } from './features/accounts/logged-in.guard';
import { unsavedChangesGuard } from './shared/unsaved-changes.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Log in · JobAssistant',
    loadComponent: () => import('./features/accounts/login').then((m) => m.Login),
  },
  {
    path: 'register',
    title: 'Create an account · JobAssistant',
    data: { register: true },
    loadComponent: () => import('./features/accounts/login').then((m) => m.Login),
  },
  {
    path: '',
    canActivate: [loggedInGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'applications' },
      {
        path: 'applications',
        title: 'Applications · JobAssistant',
        loadComponent: () =>
          import('./features/job-applications/application-list').then((m) => m.ApplicationList),
      },
      {
        path: 'applications/new',
        title: 'New application · JobAssistant',
        loadComponent: () =>
          import('./features/job-applications/application-form').then((m) => m.ApplicationForm),
      },
      {
        path: 'applications/:id',
        title: 'Application · JobAssistant',
        loadComponent: () =>
          import('./features/job-applications/application-detail').then((m) => m.ApplicationDetail),
      },
      {
        path: 'profiles',
        title: 'Profiles · JobAssistant',
        loadComponent: () => import('./features/profiles/profile-list').then((m) => m.ProfileList),
      },
      {
        path: 'profiles/new',
        title: 'New profile · JobAssistant',
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/profiles/profile-editor').then((m) => m.ProfileEditor),
      },
      {
        path: 'profiles/:id',
        title: 'Profile · JobAssistant',
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/profiles/profile-editor').then((m) => m.ProfileEditor),
      },
      {
        path: 'searches',
        title: 'Job searches · JobAssistant',
        loadComponent: () =>
          import('./features/job-searches/job-search-list').then((m) => m.JobSearchList),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
