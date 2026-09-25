import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  {
    path: 'login',
    loadComponent: () => import('./login/login.component').then(m => m.LoginComponent)
  },
  {
    // Public — no authGuard on purpose. Anyone with the link can browse the
    // gallery and submit an order request without an account.
    path: 'catalogo',
    loadComponent: () => import('./public-catalog/public-catalog.component').then(m => m.PublicCatalogComponent)
  },
  {
    path: 'pedidos-personalizados',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./custom-orders/custom-orders.component').then(m => m.CustomOrdersComponent)
  },
  {
    path: 'galeria-catalogo',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./gallery-admin/gallery-admin.component').then(m => m.GalleryAdminComponent)
  },
  {
    path: 'dashboard',
    canActivate: [authGuard],
    loadComponent: () => import('./dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'movement',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./movement/movement-wizard.component').then(m => m.MovementWizardComponent)
  },
  {
    path: 'pos',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./pos/pos.component').then(m => m.PosComponent)
  },
  {
    path: 'inventory',
    canActivate: [authGuard],
    loadComponent: () => import('./inventory/inventory-list.component').then(m => m.InventoryListComponent)
  },
  {
    path: 'customers',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./customers/customers.component').then(m => m.CustomersComponent)
  },
  {
    path: 'sales-history',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./sales-history/sales-history.component').then(m => m.SalesHistoryComponent)
  },
  {
    path: 'cash-closing',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./cash-closing/cash-closing.component').then(m => m.CashClosingComponent)
  },
  {
    path: 'top-products',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin', 'Operator'] },
    loadComponent: () => import('./top-products/top-products.component').then(m => m.TopProductsComponent)
  },
  {
    path: 'users',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./users/users.component').then(m => m.UsersComponent)
  },
  { path: '**', redirectTo: 'dashboard' }
];
