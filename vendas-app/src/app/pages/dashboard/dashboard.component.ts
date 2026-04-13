import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';

import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { apiBaseUrl } from '../../config/api-url';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  templateUrl: './dashboard.component.html',
  imports: [CommonModule, ReactiveFormsModule, ToastModule],
  providers: [MessageService],
})
export class DashboardComponent implements OnInit {
  private readonly apiBase = apiBaseUrl;

  carregando = false;

  readonly filtro = this.fb.group({
    dataInicio: [this.today(), [Validators.required]],
    dataFim: [this.today(), [Validators.required]],
  });

  totals = {
    totalDinheiro: 0,
    totalCartao: 0,
    totalPix: 0,
    totalGeral: 0,
    faturamento: 0,
    desconto: 0,
    saldoAReceber: 0,
    ticketMedio: 0,
    quantidadeVendas: 0,
  };

  constructor(
    private readonly fb: FormBuilder,
    private readonly http: HttpClient,
    private readonly messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.carregar();
  }

  pesquisar(): void {
    if (this.filtro.invalid || this.carregando) return;

    const di = String(this.filtro.value.dataInicio ?? '');
    const df = String(this.filtro.value.dataFim ?? '');
    if (di && df && di > df) {
      this.filtro.patchValue({ dataInicio: df, dataFim: di }, { emitEvent: false });
    }

    this.carregar();
  }

  formatBRL(value: number): string {
    return Number(value ?? 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
  }

  /** Período em DD/MM/AAAA — DD/MM/AAAA. */
  get periodoExibicao(): string {
    const a = this.formatIsoParaBr(String(this.filtro.value.dataInicio ?? ''));
    const b = this.formatIsoParaBr(String(this.filtro.value.dataFim ?? ''));
    if (a && b) return `${a} — ${b}`;
    return '-';
  }

  private formatIsoParaBr(iso: string): string {
    const m = iso.match(/^(\d{4})-(\d{2})-(\d{2})$/);
    if (m) return `${m[3]}/${m[2]}/${m[1]}`;
    return iso || '';
  }

  private carregar(): void {
    let dataInicio = String(this.filtro.value.dataInicio ?? '').trim();
    let dataFim = String(this.filtro.value.dataFim ?? '').trim();
    if (!dataInicio || !dataFim) return;
    if (dataInicio > dataFim) {
      const t = dataInicio;
      dataInicio = dataFim;
      dataFim = t;
      this.filtro.patchValue({ dataInicio, dataFim }, { emitEvent: false });
    }

    this.carregando = true;
    this.http
      .get<DashboardResumoApi>(`${this.apiBase}/dashboard/resumo`, {
        params: { dataInicio, dataFim },
      })
      .pipe(finalize(() => (this.carregando = false)))
      .subscribe({
        next: (r) => {
          const n = (x: unknown) => Number(x ?? 0);
          this.totals = {
            totalDinheiro: n(r.totalDinheiro ?? (r as { TotalDinheiro?: number }).TotalDinheiro),
            totalCartao: n(r.totalCartao ?? (r as { TotalCartao?: number }).TotalCartao),
            totalPix: n(r.totalPix ?? (r as { TotalPix?: number }).TotalPix),
            totalGeral: n(r.totalGeralCaixa ?? (r as { TotalGeralCaixa?: number }).TotalGeralCaixa),
            faturamento: n(r.faturamento ?? (r as { Faturamento?: number }).Faturamento),
            desconto: n(r.desconto ?? (r as { Desconto?: number }).Desconto),
            saldoAReceber: n(r.saldoAReceber ?? (r as { SaldoAReceber?: number }).SaldoAReceber),
            ticketMedio: n(r.ticketMedio ?? (r as { TicketMedio?: number }).TicketMedio),
            quantidadeVendas: Math.trunc(
              n(r.quantidadeVendas ?? (r as { QuantidadeVendas?: number }).QuantidadeVendas)
            ),
          };
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Erro ao carregar dados do dashboard' });
        },
      });
  }

  private today(): string {
    const d = new Date();
    const mm = String(d.getMonth() + 1).padStart(2, '0');
    const dd = String(d.getDate()).padStart(2, '0');
    return `${d.getFullYear()}-${mm}-${dd}`;
  }
}

interface DashboardResumoApi {
  dataInicio?: string;
  dataFim?: string;
  totalDinheiro?: number;
  totalCartao?: number;
  totalPix?: number;
  totalGeralCaixa?: number;
  quantidadeVendas?: number;
  faturamento?: number;
  desconto?: number;
  saldoAReceber?: number;
  ticketMedio?: number;
}
