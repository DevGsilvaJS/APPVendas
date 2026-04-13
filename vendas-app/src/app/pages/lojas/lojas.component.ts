import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';

import { ConfirmationService, MenuItem, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { InputMaskModule } from 'primeng/inputmask';
import { InputTextModule } from 'primeng/inputtext';
import { MenuModule } from 'primeng/menu';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { apiBaseUrl } from '../../config/api-url';

@Component({
  selector: 'app-lojas',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    ButtonModule,
    DialogModule,
    InputMaskModule,
    InputTextModule,
    TableModule,
    ToastModule,
    MenuModule,
    ConfirmDialogModule,
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './lojas.component.html',
  styleUrl: './lojas.component.css',
})
export class LojasComponent {
  private readonly apiBase = apiBaseUrl;

  lojas: LojaDto[] = [];
  carregando = false;

  modalAberta = false;
  editandoId: number | null = null;

  opcoesMenu: MenuItem[] = [];
  private lojaMenuRef: LojaDto | null = null;

  readonly form = this.fb.group({
    cnpj: ['', [Validators.required]],
    fantasia: ['', [Validators.required]],
    razaoSocial: ['', [Validators.required]],
    celular: [''],
    endereco: [''],
  });

  constructor(
    private readonly fb: FormBuilder,
    private readonly http: HttpClient,
    private readonly messageService: MessageService,
    private readonly confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.listar();
  }

  listar(): void {
    this.carregando = true;
    this.http.get<LojaDto[]>(`${this.apiBase}/lojas`).subscribe({
      next: (resp) => {
        this.lojas = resp ?? [];
        this.carregando = false;
      },
      error: () => {
        this.lojas = [];
        this.carregando = false;
        this.messageService.add({ severity: 'error', summary: 'Erro ao carregar lojas' });
      },
    });
  }

  nova(): void {
    this.editandoId = null;
    this.form.reset({ cnpj: '', fantasia: '', razaoSocial: '', celular: '', endereco: '' });
    this.modalAberta = true;
  }

  editar(loja: LojaDto): void {
    this.editandoId = loja.id;
    this.form.reset({
      cnpj: loja.cnpj,
      fantasia: loja.fantasia,
      razaoSocial: loja.razaoSocial,
      celular: loja.celular,
      endereco: loja.endereco,
    });
    this.modalAberta = true;
  }

  abrirMenuOpcoes(event: Event, loja: LojaDto, menu: { toggle: (e: Event) => void }): void {
    this.lojaMenuRef = loja;
    this.opcoesMenu = [
      {
        label: 'Editar',
        icon: 'pi pi-pencil',
        command: () => this.lojaMenuRef && this.editar(this.lojaMenuRef),
      },
      {
        label: 'Excluir',
        icon: 'pi pi-trash',
        command: () => this.lojaMenuRef && this.confirmarRemover(this.lojaMenuRef),
      },
    ];
    menu.toggle(event);
  }

  confirmarRemover(loja: LojaDto): void {
    this.confirmationService.confirm({
      header: 'Excluir loja',
      message: `Deseja realmente excluir a loja "${loja.fantasia}"? O processo é irreversível.`,
      icon: 'pi pi-exclamation-triangle',
      acceptButtonStyleClass: 'p-button-danger',
      acceptLabel: 'Sim, excluir',
      rejectLabel: 'Cancelar',
      accept: () => this.remover(loja),
    });
  }

  remover(loja: LojaDto): void {
    this.http.delete(`${this.apiBase}/lojas/${loja.id}`).subscribe({
      next: () => {
        this.lojas = this.lojas.filter((l) => l.id !== loja.id);
        this.messageService.add({ severity: 'info', summary: 'Loja removida' });
      },
      error: (err) => {
        const msg = err?.error?.message ?? 'Erro ao remover loja';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }

  salvar(): void {
    if (this.form.invalid) return;

    const raw = this.form.getRawValue();
    const payload = {
      cnpj: raw.cnpj ?? '',
      fantasia: raw.fantasia ?? '',
      razaoSocial: raw.razaoSocial ?? '',
      celular: raw.celular ?? '',
      endereco: raw.endereco ?? '',
    };

    const req$ =
      this.editandoId != null
        ? this.http.put<LojaDto>(`${this.apiBase}/lojas/${this.editandoId}`, payload)
        : this.http.post<LojaDto>(`${this.apiBase}/lojas`, payload);

    req$.subscribe({
      next: (dto) => {
        this.lojas = [dto, ...this.lojas.filter((l) => l.id !== dto.id)];
        this.modalAberta = false;
        this.messageService.add({ severity: 'success', summary: this.editandoId != null ? 'Loja atualizada' : 'Loja cadastrada' });
      },
      error: (err) => {
        const msg = err?.error?.message ?? 'Erro ao salvar loja';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }
}

interface LojaDto {
  id: number;
  cnpj: string;
  fantasia: string;
  razaoSocial: string;
  celular: string;
  endereco: string;
}

