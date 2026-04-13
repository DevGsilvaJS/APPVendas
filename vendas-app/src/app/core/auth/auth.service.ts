import { isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';

import { STORAGE_SESSION, STORAGE_USERS, type StoredUser, type UserPublic } from './auth.models';
import { hashPassword } from './password-hash';

const DEFAULT_ADMIN_USER = 'admin';
const DEFAULT_ADMIN_PASS = 'admin';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly platformId = inject(PLATFORM_ID);

  /** Usuário logado (nome), só no browser */
  private readonly sessionUsuario = signal<string | null>(null);

  readonly usuarioLogado = computed(() => this.sessionUsuario());

  constructor() {
    if (isPlatformBrowser(this.platformId)) {
      this.sessionUsuario.set(localStorage.getItem(STORAGE_SESSION));
      void this.ensureSeedUsers();
    }
  }

  isAuthenticated(): boolean {
    if (!isPlatformBrowser(this.platformId)) return false;
    return !!localStorage.getItem(STORAGE_SESSION);
  }

  async login(usuario: string, senha: string): Promise<boolean> {
    if (!isPlatformBrowser(this.platformId)) return false;
    await this.ensureSeedUsers();
    const u = usuario.trim().toLowerCase();
    const users = this.readUsers();
    const row = users.find((x) => x.usuario.toLowerCase() === u);
    if (!row) return false;
    const h = await hashPassword(senha);
    if (h !== row.senhaHash) return false;
    localStorage.setItem(STORAGE_SESSION, row.usuario);
    this.sessionUsuario.set(row.usuario);
    return true;
  }

  logout(): void {
    if (!isPlatformBrowser(this.platformId)) return;
    localStorage.removeItem(STORAGE_SESSION);
    this.sessionUsuario.set(null);
  }

  listUsersPublic(): UserPublic[] {
    return this.readUsers().map(({ id, usuario }) => ({ id, usuario }));
  }

  async addUser(usuario: string, senha: string): Promise<{ ok: true } | { ok: false; error: string }> {
    if (!isPlatformBrowser(this.platformId)) return { ok: false, error: 'Indisponível.' };
    await this.ensureSeedUsers();
    const nome = usuario.trim();
    if (!nome) return { ok: false, error: 'Informe o usuário.' };
    if (nome.length < 2) return { ok: false, error: 'Usuário muito curto.' };
    if (!senha || senha.length < 3) return { ok: false, error: 'Senha deve ter ao menos 3 caracteres.' };
    const users = this.readUsers();
    if (users.some((x) => x.usuario.toLowerCase() === nome.toLowerCase())) {
      return { ok: false, error: 'Usuário já existe.' };
    }
    const id = globalThis.crypto?.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(36).slice(2)}`;
    users.push({ id, usuario: nome, senhaHash: await hashPassword(senha) });
    this.writeUsers(users);
    return { ok: true };
  }

  async updateUser(
    id: string,
    novoUsuario: string,
    novaSenha?: string
  ): Promise<{ ok: true } | { ok: false; error: string }> {
    if (!isPlatformBrowser(this.platformId)) return { ok: false, error: 'Indisponível.' };
    const nome = novoUsuario.trim();
    if (!nome) return { ok: false, error: 'Informe o usuário.' };
    if (nome.length < 2) return { ok: false, error: 'Usuário muito curto.' };
    const senhaTrim = novaSenha?.trim() ?? '';
    if (senhaTrim.length > 0 && senhaTrim.length < 3) {
      return { ok: false, error: 'Senha deve ter ao menos 3 caracteres ou ficar em branco.' };
    }

    const users = this.readUsers();
    const idx = users.findIndex((x) => x.id === id);
    if (idx < 0) return { ok: false, error: 'Usuário não encontrado.' };

    const dup = users.some((x, i) => i !== idx && x.usuario.toLowerCase() === nome.toLowerCase());
    if (dup) return { ok: false, error: 'Usuário já existe.' };

    const old = users[idx];
    const senhaHash =
      senhaTrim.length > 0 ? await hashPassword(senhaTrim) : old.senhaHash;
    users[idx] = { id: old.id, usuario: nome, senhaHash };
    this.writeUsers(users);

    const current = localStorage.getItem(STORAGE_SESSION);
    if (current && current.toLowerCase() === old.usuario.toLowerCase()) {
      localStorage.setItem(STORAGE_SESSION, nome);
      this.sessionUsuario.set(nome);
    }

    return { ok: true };
  }

  removeUser(id: string): { ok: true } | { ok: false; error: string } {
    if (!isPlatformBrowser(this.platformId)) return { ok: false, error: 'Indisponível.' };
    const users = this.readUsers();
    const target = users.find((x) => x.id === id);
    if (!target) return { ok: false, error: 'Usuário não encontrado.' };
    const current = localStorage.getItem(STORAGE_SESSION);
    if (current && target.usuario.toLowerCase() === current.toLowerCase()) {
      return { ok: false, error: 'Não é possível excluir o usuário logado.' };
    }
    if (users.length <= 1) return { ok: false, error: 'Deve existir ao menos um usuário.' };
    this.writeUsers(users.filter((x) => x.id !== id));
    return { ok: true };
  }

  private readUsers(): StoredUser[] {
    if (!isPlatformBrowser(this.platformId)) return [];
    try {
      const raw = localStorage.getItem(STORAGE_USERS);
      if (!raw) return [];
      const parsed = JSON.parse(raw) as unknown;
      if (!Array.isArray(parsed)) return [];
      return parsed.filter(
        (x): x is StoredUser =>
          typeof x === 'object' &&
          x !== null &&
          'id' in x &&
          'usuario' in x &&
          'senhaHash' in x &&
          typeof (x as StoredUser).id === 'string' &&
          typeof (x as StoredUser).usuario === 'string' &&
          typeof (x as StoredUser).senhaHash === 'string'
      );
    } catch {
      return [];
    }
  }

  private writeUsers(users: StoredUser[]): void {
    localStorage.setItem(STORAGE_USERS, JSON.stringify(users));
  }

  private async ensureSeedUsers(): Promise<void> {
    if (!isPlatformBrowser(this.platformId)) return;
    let users = this.readUsers();
    if (users.length > 0) return;
    const senhaHash = await hashPassword(DEFAULT_ADMIN_PASS);
    users = [{ id: 'seed-admin', usuario: DEFAULT_ADMIN_USER, senhaHash }];
    this.writeUsers(users);
  }
}
