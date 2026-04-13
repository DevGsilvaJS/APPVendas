import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputMaskModule } from 'primeng/inputmask';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

import { ReceitaComponent, ReceitaModel } from '../receita/receita.component';
import { apiBaseUrl } from '../../config/api-url';

@Component({
  selector: 'app-clientes',
  standalone: true,
  imports: [CommonModule, FormsModule, TableModule, ButtonModule, DialogModule, InputTextModule, InputMaskModule, ToastModule, ReceitaComponent],
  providers: [MessageService],
  templateUrl: './clientes.component.html',
  styleUrl: './clientes.component.css',
})
export class ClientesComponent {
  private readonly apiBase = apiBaseUrl;

  query = '';
  carregando = false;

  clientes: ClienteDto[] = [];

  modalCadastroAberta = false;
  novoNome = '';
  novoCelular = '';
  novoDataNascimento = '';
  salvando = false;

  modalReceitasAberta = false;
  clienteReceitasNome: string | null = null;
  cliReceitaAtual: ClienteDto | null = null;
  receitas: ClienteReceitaDto[] = [];
  carregandoReceitas = false;

  receitaSelecionadaId: number | null = null;
  receitaVisualizacao: ReceitaModel | null = null;
  receitaDetalheOs: number | null = null;
  carregandoReceitaLinha = false;

  constructor(private readonly http: HttpClient, private readonly messageService: MessageService) {
    this.query = '%';
    this.pesquisar();
  }

  pesquisar(): void {
    if (this.carregando) return;
    const nome = String(this.query ?? '').trim();
    if (!nome) {
      this.clientes = [];
      this.messageService.add({ severity: 'warn', summary: 'Digite um nome (ou % para todos)' });
      return;
    }

    this.carregando = true;
    this.http
      .get<ClienteApiRow[]>(`${this.apiBase}/clientes`, { params: { nome } })
      .pipe(finalize(() => (this.carregando = false)))
      .subscribe({
        next: (resp) => {
          this.clientes = (resp ?? []).map((c) => this.normalizarClienteLista(c));
        },
        error: () => {
          this.clientes = [];
          this.messageService.add({ severity: 'error', summary: 'Erro ao carregar clientes' });
        },
      });
  }

  abrirCadastro(): void {
    this.novoNome = '';
    this.novoCelular = '';
    this.novoDataNascimento = '';
    this.modalCadastroAberta = true;
  }

  salvar(): void {
    if (this.salvando) return;
    const nome = String(this.novoNome ?? '').trim().toUpperCase();
    if (!nome) {
      this.messageService.add({ severity: 'warn', summary: 'Informe o nome do cliente' });
      return;
    }

    const celular = String(this.novoCelular ?? '').trim();
    const dn = String(this.novoDataNascimento ?? '').trim();
    const body: { nome: string; celular?: string; dataNascimento?: string } = { nome };
    if (celular) body.celular = celular;
    if (dn) body.dataNascimento = dn;

    this.salvando = true;
    this.http
      .post<ClienteApiRow>(`${this.apiBase}/clientes`, body)
      .pipe(finalize(() => (this.salvando = false)))
      .subscribe({
        next: (resp) => {
          const cli = this.normalizarClienteLista(resp);
          this.clientes = [cli, ...this.clientes.filter((c) => c.id !== cli.id)];
          this.modalCadastroAberta = false;
          this.messageService.add({ severity: 'success', summary: 'Cliente adicionado' });
        },
        error: (err) => {
          const msg = err?.error?.message ?? 'Erro ao adicionar cliente';
          this.messageService.add({ severity: 'error', summary: msg });
        },
      });
  }

  abrirReceitas(cli: ClienteDto): void {
    this.modalReceitasAberta = true;
    this.clienteReceitasNome = cli.nome;
    this.cliReceitaAtual = cli;
    this.receitas = [];
    this.receitaVisualizacao = null;
    this.receitaSelecionadaId = null;
    this.receitaDetalheOs = null;
    this.carregandoReceitas = true;

    this.http
      .get<unknown[]>(`${this.apiBase}/clientes/${cli.id}/receitas`)
      .pipe(finalize(() => (this.carregandoReceitas = false)))
      .subscribe({
        next: (resp) => {
          this.receitas = (resp ?? []).map((x) => this.normalizarReceitaListItem(x));
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Erro ao carregar receitas' });
        },
      });
  }

  onFecharModalReceitas(): void {
    this.receitas = [];
    this.cliReceitaAtual = null;
    this.clienteReceitasNome = null;
    this.receitaVisualizacao = null;
    this.receitaSelecionadaId = null;
    this.receitaDetalheOs = null;
    this.carregandoReceitaLinha = false;
    this.carregandoReceitas = false;
  }

  isReceitaRowActive(r: ClienteReceitaDto): boolean {
    return this.receitaSelecionadaId === r.id;
  }

  selecionarReceita(r: ClienteReceitaDto): void {
    if (!this.cliReceitaAtual) return;
    this.receitaSelecionadaId = r.id;
    this.carregandoReceitaLinha = true;
    this.receitaVisualizacao = null;

    const cliId = this.cliReceitaAtual.id;
    this.http
      .get<unknown>(`${this.apiBase}/clientes/${cliId}/receitas/${r.id}`)
      .pipe(finalize(() => (this.carregandoReceitaLinha = false)))
      .subscribe({
        next: (resp) => {
          const model = this.unwrapReceitaModel(resp);
          if (!model) {
            this.messageService.add({ severity: 'warn', summary: 'Receita sem dados gravados.' });
            return;
          }
          this.receitaVisualizacao = model;
          this.receitaDetalheOs = r.os ?? null;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Erro ao carregar a receita' });
        },
      });
  }

  private normalizarReceitaListItem(x: unknown): ClienteReceitaDto {
    const o = x as Record<string, unknown>;
    const id = Number(o['id'] ?? o['Id'] ?? 0);
    const data = String(o['data'] ?? o['Data'] ?? '');
    const rawOs = o['os'] ?? o['Os'];
    const os = rawOs == null || rawOs === '' ? null : Number(rawOs);
    return { id, data, os: Number.isFinite(os as number) ? (os as number) : null };
  }

  private unwrapReceitaModel(resp: unknown): ReceitaModel | null {
    const o = resp as Record<string, unknown>;
    const m = o['model'] ?? o['Model'];
    if (m && typeof m === 'object') {
      return m as ReceitaModel;
    }
    return null;
  }

  formatDateBR(value: string | null | undefined): string {
    if (!value) return '-';
    const s = String(value);
    const m = s.match(/^(\d{4})-(\d{2})-(\d{2})/);
    if (m) return `${m[3]}/${m[2]}/${m[1]}`;
    return s;
  }

  private normalizarClienteLista(c: ClienteApiRow): ClienteDto {
    return {
      id: Number(c.id),
      nome: String(c.nome ?? ''),
      celular: c.celular == null ? '' : String(c.celular),
      dataNascimento: c.dataNascimento == null || c.dataNascimento === '' ? null : String(c.dataNascimento),
    };
  }
}

interface ClienteApiRow {
  id: number;
  nome: string;
  celular?: string | null;
  dataNascimento?: string | null;
}

interface ClienteDto {
  id: number;
  nome: string;
  celular: string;
  dataNascimento: string | null;
}

interface ClienteReceitaDto {
  id: number;
  data: string;
  os: number | null;
}
