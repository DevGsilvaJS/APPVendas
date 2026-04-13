import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DropdownModule } from 'primeng/dropdown';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { MenuItem, MessageService } from 'primeng/api';
import { MenuModule } from 'primeng/menu';
import { apiBaseUrl } from '../../config/api-url';

type StatusOption = { label: string; value: number };

interface FormaPagamentoVm {
  id: number;
  meioPagamentoId: number;
  meioDescricao: string;
  descricao: string;
  numeroParcela: number;
  status: number;
}

interface MeioPagamentoVm {
  id: number;
  descricao: string;
  status: number;
  formas: Array<{
    id: number;
    meioPagamentoId: number;
    descricao: string;
    numeroParcela: number;
    status: number;
  }>;
}

@Component({
  selector: 'app-formas-pagamento',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    TableModule,
    ButtonModule,
    DialogModule,
    DropdownModule,
    InputTextModule,
    InputNumberModule,
    ToastModule,
    MenuModule,
  ],
  providers: [MessageService],
  templateUrl: './formas-pagamento.component.html',
  styleUrl: './formas-pagamento.component.css',
})
export class FormasPagamentoComponent implements OnInit {
  private readonly apiBase = apiBaseUrl;

  readonly statusOptions: StatusOption[] = [
    { label: 'Ativo', value: 1 },
    { label: 'Inativo', value: 0 },
  ];

  meios: MeioPagamentoVm[] = [];
  formas: FormaPagamentoVm[] = [];
  carregando = false;

  modalAberta = false;
  editandoId: number | null = null;
  salvando = false;

  opcoesMenu: MenuItem[] = [];
  private formaMenuRef: FormaPagamentoVm | null = null;

  readonly form = this.fb.group({
    meioPagamentoId: [null as number | null, [Validators.required, Validators.min(1)]],
    descricao: ['', [Validators.required]],
    numeroParcela: [1, [Validators.required, Validators.min(1)]],
    status: [1, [Validators.required]],
  });

  constructor(
    private readonly http: HttpClient,
    private readonly fb: FormBuilder,
    private readonly messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando = true;
    this.http.get<MeioPagamentoVm[]>(`${this.apiBase}/meios-pagamento`, { params: { somenteAtivos: false } }).subscribe({
      next: (resp) => {
        this.meios = resp ?? [];
        this.formas = this.flattenFormas(this.meios);
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Erro ao carregar formas de pagamento' });
      },
      complete: () => {
        this.carregando = false;
      },
    });
  }

  abrirNovo(): void {
    this.editandoId = null;
    this.form.reset({ meioPagamentoId: null, descricao: '', numeroParcela: 1, status: 1 });
    this.modalAberta = true;
  }

  editar(forma: FormaPagamentoVm): void {
    this.editandoId = forma.id;
    this.form.reset({
      meioPagamentoId: forma.meioPagamentoId,
      descricao: forma.descricao,
      numeroParcela: forma.numeroParcela,
      status: forma.status,
    });
    this.modalAberta = true;
  }

  abrirMenuOpcoes(event: Event, forma: FormaPagamentoVm, menu: { toggle: (e: Event) => void }): void {
    this.formaMenuRef = forma;
    this.opcoesMenu = [
      {
        label: 'Editar',
        icon: 'pi pi-pencil',
        command: () => this.formaMenuRef && this.editar(this.formaMenuRef),
      },
    ];
    menu.toggle(event);
  }

  salvar(): void {
    if (this.form.invalid || this.salvando) return;

    const raw = this.form.getRawValue();
    const meioPagamentoId = Number(raw.meioPagamentoId ?? 0);
    const descricao = String(raw.descricao ?? '');
    const numeroParcela = Number(raw.numeroParcela ?? 1);
    const status = Number(raw.status ?? 1);

    this.salvando = true;

    if (!this.editandoId) {
      this.http
        .post(`${this.apiBase}/formas-pagamento`, { meioPagamentoId, descricao, numeroParcela, status })
        .subscribe({
          next: () => {
            this.messageService.add({ severity: 'success', summary: 'Forma de pagamento criada' });
            this.modalAberta = false;
            this.carregar();
          },
          error: (err) => {
            const msg = err?.error?.message ?? 'Erro ao criar forma de pagamento';
            this.messageService.add({ severity: 'error', summary: msg });
          },
          complete: () => (this.salvando = false),
        });
      return;
    }

    this.http
      .put(`${this.apiBase}/formas-pagamento/${this.editandoId}`, { descricao, numeroParcela, status })
      .subscribe({
        next: () => {
          this.messageService.add({ severity: 'success', summary: 'Forma de pagamento atualizada' });
          this.modalAberta = false;
          this.carregar();
        },
        error: (err) => {
          const msg = err?.error?.message ?? 'Erro ao atualizar forma de pagamento';
          this.messageService.add({ severity: 'error', summary: msg });
        },
        complete: () => (this.salvando = false),
      });
  }

  private flattenFormas(meios: MeioPagamentoVm[]): FormaPagamentoVm[] {
    const list: FormaPagamentoVm[] = [];
    for (const m of meios ?? []) {
      for (const f of m.formas ?? []) {
        list.push({
          id: f.id,
          meioPagamentoId: f.meioPagamentoId,
          meioDescricao: m.descricao,
          descricao: f.descricao,
          numeroParcela: f.numeroParcela,
          status: f.status,
        });
      }
    }
    return list.sort((a, b) => `${a.meioDescricao}-${a.descricao}`.localeCompare(`${b.meioDescricao}-${b.descricao}`));
  }
}

