import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';
import { guestGuard } from './core/auth/guest.guard';
import { AppLayoutComponent } from './layouts/app-layout/app-layout.component';
import { ClientesComponent } from './pages/clientes/clientes.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { FechamentoCaixaComponent } from './pages/fechamento-caixa/fechamento-caixa.component';
import { FormasPagamentoComponent } from './pages/formas-pagamento/formas-pagamento.component';
import { LojasComponent } from './pages/lojas/lojas.component';
import { LoginComponent } from './pages/login/login.component';
import { OsPrintComponent } from './pages/os-print/os-print.component';
import { UsuariosComponent } from './pages/usuarios/usuarios.component';
import { VendasComponent } from './pages/vendas/vendas.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },

  { path: 'login', component: LoginComponent, canActivate: [guestGuard], title: 'Login - APPVendas' },

  { path: 'os/:id/imprimir', component: OsPrintComponent, canActivate: [authGuard], title: 'Impressão O.S - APPVendas' },

  {
    path: '',
    component: AppLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent, title: 'Dashboard - APPVendas' },
      { path: 'usuarios', component: UsuariosComponent, title: 'Usuários - APPVendas' },
      { path: 'vendas', component: VendasComponent, title: 'Vendas - APPVendas' },
      { path: 'clientes', component: ClientesComponent, title: 'Clientes - APPVendas' },
      { path: 'lojas', component: LojasComponent, title: 'Loja - APPVendas' },
      { path: 'formas-pagamento', component: FormasPagamentoComponent, title: 'Formas de Pagamento - APPVendas' },
      { path: 'fechamento-caixa', component: FechamentoCaixaComponent, title: 'Fechamento de Caixa - APPVendas' },
    ],
  },

  { path: '**', redirectTo: 'dashboard' },
];
