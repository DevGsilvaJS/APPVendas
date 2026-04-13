import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';

import { ConfirmationService, MenuItem, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputTextModule } from 'primeng/inputtext';
import { MenuModule } from 'primeng/menu';
import { TableModule } from 'primeng/table';
import { TabViewModule } from 'primeng/tabview';
import { ToastModule } from 'primeng/toast';

import type { UserPublic } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-usuarios',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    TableModule,
    TabViewModule,
    ButtonModule,
    InputTextModule,
    MenuModule,
    ToastModule,
    ConfirmDialogModule,
  ],
  templateUrl: './usuarios.component.html',
  styleUrl: './usuarios.component.css',
  providers: [MessageService, ConfirmationService],
})
export class UsuariosComponent implements OnInit {
  usuarios: UserPublic[] = [];
  salvando = false;
  editandoId: string | null = null;
  activeTabIndex = 0;

  opcoesMenu: MenuItem[] = [];
  private usuarioMenuRef: UserPublic | null = null;

  readonly form = this.fb.group({
    usuario: ['', [Validators.required, Validators.minLength(2)]],
    senha: [''],
  });

  constructor(
    private readonly fb: FormBuilder,
    private readonly auth: AuthService,
    private readonly messageService: MessageService,
    private readonly confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    this.usuarios = this.auth.listUsersPublic();
  }

  abrirCadastro(): void {
    this.editandoId = null;
    this.form.reset({ usuario: '', senha: '' });
    this.activeTabIndex = 1;
  }

  abrirMenuOpcoes(event: Event, u: UserPublic, menu: { toggle: (e: Event) => void }): void {
    this.usuarioMenuRef = u;
    this.opcoesMenu = [
      {
        label: 'Editar',
        icon: 'pi pi-pencil',
        command: () => this.usuarioMenuRef && this.iniciarEdicao(this.usuarioMenuRef),
      },
      {
        label: 'Excluir',
        icon: 'pi pi-trash',
        command: () => this.usuarioMenuRef && this.confirmarExclusao(this.usuarioMenuRef),
      },
    ];
    menu.toggle(event);
  }

  iniciarEdicao(u: UserPublic): void {
    this.editandoId = u.id;
    this.form.patchValue({ usuario: u.usuario, senha: '' });
    this.activeTabIndex = 1;
  }

  voltarParaLista(): void {
    this.activeTabIndex = 0;
    this.editandoId = null;
    this.form.reset();
  }

  async salvar(): Promise<void> {
    if (this.form.invalid || this.salvando) return;

    const usuario = String(this.form.value.usuario ?? '').trim();
    const senha = String(this.form.value.senha ?? '').trim();

    if (this.editandoId) {
      if (senha.length > 0 && senha.length < 3) {
        this.messageService.add({
          severity: 'error',
          summary: 'Senha com menos de 3 caracteres. Deixe em branco para manter a atual.',
        });
        return;
      }
      this.salvando = true;
      const r = await this.auth.updateUser(this.editandoId, usuario, senha.length > 0 ? senha : undefined);
      this.salvando = false;
      if (!r.ok) {
        this.messageService.add({ severity: 'error', summary: r.error });
        return;
      }
      this.messageService.add({ severity: 'success', summary: 'Usuário atualizado.' });
      this.voltarParaLista();
      this.refresh();
      return;
    }

    if (senha.length < 3) {
      this.messageService.add({ severity: 'warn', summary: 'Informe a senha (mínimo 3 caracteres).' });
      return;
    }
    this.salvando = true;
    const r = await this.auth.addUser(usuario, senha);
    this.salvando = false;
    if (!r.ok) {
      this.messageService.add({ severity: 'error', summary: r.error });
      return;
    }
    this.messageService.add({ severity: 'success', summary: 'Usuário cadastrado.' });
    this.voltarParaLista();
    this.refresh();
  }

  confirmarExclusao(u: UserPublic): void {
    this.confirmationService.confirm({
      header: 'Excluir usuário',
      message: `Deseja realmente excluir o usuário "${u.usuario}"? O processo é irreversível.`,
      icon: 'pi pi-exclamation-triangle',
      acceptButtonStyleClass: 'p-button-danger',
      acceptLabel: 'Sim, excluir',
      rejectLabel: 'Cancelar',
      accept: () => this.excluir(u),
    });
  }

  excluir(u: UserPublic): void {
    const r = this.auth.removeUser(u.id);
    if (!r.ok) {
      this.messageService.add({ severity: 'error', summary: r.error });
      return;
    }
    if (this.editandoId === u.id) this.voltarParaLista();
    this.refresh();
    this.messageService.add({ severity: 'success', summary: 'Usuário removido.' });
  }

  tituloCadastro(): string {
    return this.editandoId ? 'Editar usuário' : 'Novo usuário';
  }
}
