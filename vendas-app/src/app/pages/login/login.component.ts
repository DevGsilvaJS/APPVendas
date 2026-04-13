import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';

function safeReturnUrl(raw: unknown): string {
  if (typeof raw !== 'string' || !raw.startsWith('/') || raw.startsWith('//')) return '/dashboard';
  return raw;
}

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css',
})
export class LoginComponent {
  erro = false;
  carregando = false;

  readonly form = this.fb.group({
    usuario: ['', [Validators.required]],
    senha: ['', [Validators.required]],
  });

  constructor(
    private readonly fb: FormBuilder,
    private readonly router: Router,
    private readonly route: ActivatedRoute,
    private readonly auth: AuthService
  ) {}

  async logar(): Promise<void> {
    if (this.form.invalid || this.carregando) return;
    this.erro = false;
    this.carregando = true;
    const v = this.form.getRawValue();
    try {
      const ok = await this.auth.login(String(v.usuario ?? ''), String(v.senha ?? ''));
      if (!ok) {
        this.erro = true;
        return;
      }
      const url = safeReturnUrl(this.route.snapshot.queryParams['returnUrl']);
      await this.router.navigateByUrl(url);
    } finally {
      this.carregando = false;
    }
  }
}
