import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { CalendarModule } from 'primeng/calendar';
import { InputTextModule } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { apiBaseUrl } from '../../config/api-url';

@Component({
  selector: 'app-fechamento-caixa',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ButtonModule, CalendarModule, InputTextModule, TableModule],
  template: `
    <div class="fc-page">
      <div class="fc-card">
        <div class="d-flex align-items-start justify-content-between gap-3 flex-wrap mb-3">
          <div>
            <div class="h5 mb-0">Fechamento de Caixa</div>
            <div class="text-muted small">Pesquise por data (padrão: hoje).</div>
          </div>

          <form class="d-flex align-items-end gap-2 flex-wrap" [formGroup]="form">
            <div>
              <label class="form-label">Data</label>
              <p-calendar
                styleClass="v-control"
                inputStyleClass="w-100"
                [showIcon]="true"
                dateFormat="dd/mm/yy"
                formControlName="data"
              />
            </div>
            <button pButton type="button" icon="pi pi-search" label="Pesquisar" (click)="aplicar()"></button>
          </form>
        </div>

        <p-table
          #dt
          [value]="vendas"
          [paginator]="true"
          [rows]="10"
          [rowsPerPageOptions]="[10, 25, 50]"
          [globalFilterFields]="['osStr', 'cliente']"
          [filterDelay]="0"
          [showCurrentPageReport]="true"
          currentPageReportTemplate="Mostrando {first} a {last} de {totalRecords}"
          [responsiveLayout]="'scroll'"
          [tableStyle]="{ 'min-width': '900px' }"
        >
          <ng-template pTemplate="caption">
            <div class="d-flex align-items-center gap-2 flex-wrap">
              <div class="flex-grow-1 d-flex justify-content-center">
                <div class="d-flex align-items-center gap-2 flex-wrap w-100" style="max-width: 760px;">
                  <span class="p-input-icon-left flex-grow-1" style="min-width: 240px;">
                    <i class="pi pi-search"></i>
                    <input
                      pInputText
                      type="text"
                      class="w-100 v-control"
                      placeholder="Pesquisar por O.S ou cliente…"
                      (input)="dt.filterGlobal($any($event.target).value, 'contains')"
                    />
                  </span>
                </div>
              </div>
            </div>
          </ng-template>

          <ng-template pTemplate="header">
            <tr>
              <th style="width: 120px;">O.S</th>
              <th>Cliente</th>
              <th style="width: 130px;" class="text-end">Dinheiro</th>
              <th style="width: 130px;" class="text-end">Cartão</th>
              <th style="width: 130px;" class="text-end">Pix</th>
              <th style="width: 140px;" class="text-end">Total dia</th>
            </tr>
          </ng-template>

          <ng-template pTemplate="body" let-row>
            <tr [class.fc-row-cancelada]="row.cancelada">
              <td>
                <span [class.fc-os-cancelada]="row.cancelada">{{ textoOsCaixa(row) }}</span>
              </td>
              <td>{{ row.cliente }}</td>
              <td class="text-end">{{ formatBRL(row.dinheiro) }}</td>
              <td class="text-end">{{ formatBRL(row.cartao) }}</td>
              <td class="text-end">{{ formatBRL(row.pix) }}</td>
              <td class="text-end fw-semibold">{{ formatBRL(row.total) }}</td>
            </tr>
          </ng-template>

          <ng-template pTemplate="emptymessage">
            <tr>
              <td colspan="6" class="text-center text-muted py-4">Nenhum registro para a data selecionada.</td>
            </tr>
          </ng-template>

          <ng-template pTemplate="footer">
            <tr>
              <td colspan="2" class="fw-semibold">TOTAL DO DIA</td>
              <td class="text-end fw-semibold">{{ formatBRL(totalDinheiro) }}</td>
              <td class="text-end fw-semibold">{{ formatBRL(totalCartao) }}</td>
              <td class="text-end fw-semibold">{{ formatBRL(totalPix) }}</td>
              <td class="text-end fw-semibold">{{ formatBRL(totalGeral) }}</td>
            </tr>
          </ng-template>
        </p-table>

      </div>
    </div>
  `,
  styles: [
    `
      .fc-page {
        width: 100%;
      }

      .fc-card {
        background: #fff;
        border: 1px solid var(--app-border, rgba(15, 23, 42, 0.12));
        border-radius: var(--app-radius, 14px);
        box-shadow: var(--app-shadow-sm, 0 6px 16px rgba(2, 6, 23, 0.08));
        padding: 1rem;
      }

      .form-label {
        display: block;
        width: 100%;
      }

      :host {
        --v-control-height: var(--app-control-height);
        --v-control-radius: 0.75rem;
        --v-control-padding-y: 0.2rem;
        --v-control-padding-x: 0.5rem;
      }

      :host ::ng-deep .v-control .p-inputtext,
      :host ::ng-deep .v-control.p-inputtext,
      :host ::ng-deep .v-control.p-calendar,
      :host ::ng-deep .v-control.p-calendar .p-inputtext {
        height: var(--v-control-height) !important;
        min-height: var(--v-control-height) !important;
        border-radius: var(--v-control-radius) !important;
        padding: var(--v-control-padding-y) var(--v-control-padding-x) !important;
        font-size: var(--app-font-size);
      }

      :host ::ng-deep .p-datatable .p-datatable-thead > tr > th {
        font-size: 0.85rem;
        text-transform: uppercase;
        letter-spacing: 0.06em;
        color: rgba(15, 23, 42, 0.72);
        background: rgba(15, 23, 42, 0.03);
      }

      :host ::ng-deep .p-datatable .p-datatable-tfoot > tr > td {
        background: rgba(15, 46, 87, 0.04);
      }

      .fc-row-cancelada {
        opacity: 0.92;
      }

      .fc-os-cancelada {
        font-weight: 700;
        color: rgba(153, 27, 27, 0.95);
        text-transform: uppercase;
        letter-spacing: 0.04em;
      }
    `,
  ],
})
export class FechamentoCaixaComponent {
  private readonly apiBase = apiBaseUrl;

  readonly form = this.fb.group({
    data: [new Date()],
  });

  vendas: FechamentoVendaView[] = [];

  constructor(private readonly fb: FormBuilder, private readonly http: HttpClient) {
    this.aplicar();
  }

  aplicar(): void {
    const data = this.form.value.data ?? new Date();
    const iso = toISODate(data);

    this.http.get<FechamentoCaixaResponse>(`${this.apiBase}/caixa/fechamento`, { params: { data: iso } }).subscribe({
      next: (resp) => {
        const vendas = resp?.vendas ?? [];
        this.vendas = vendas.map((v) => ({
          pedidoId: v.pedidoId,
          os: v.os,
          osStr: String(v.os ?? ''),
          cliente: v.cliente,
          dinheiro: Number(v.dinheiro ?? 0),
          cartao: Number(v.cartao ?? 0),
          pix: Number(v.pix ?? 0),
          total: Number(v.total ?? 0),
          cancelada: Boolean(v.cancelada ?? (v as { Cancelada?: boolean }).Cancelada),
        }));
      },
      error: () => {
        this.vendas = [];
      },
    });
  }

  get totalDinheiro(): number {
    return round2(this.vendas.reduce((acc, l) => acc + (l.dinheiro ?? 0), 0));
  }
  get totalCartao(): number {
    return round2(this.vendas.reduce((acc, l) => acc + (l.cartao ?? 0), 0));
  }
  get totalPix(): number {
    return round2(this.vendas.reduce((acc, l) => acc + (l.pix ?? 0), 0));
  }
  get totalGeral(): number {
    return round2(this.vendas.reduce((acc, l) => acc + (l.total ?? 0), 0));
  }

  formatBRL(valor: number): string {
    return (valor ?? 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
  }

  /** Nº da O.S + "CANCELADA" quando a venda estiver cancelada. */
  textoOsCaixa(row: FechamentoVendaView): string {
    const n = row.os ?? 0;
    return row.cancelada ? `${n} CANCELADA` : String(n);
  }

}

interface FechamentoCaixaResponse {
  data: string;
  vendas: Array<{
    pedidoId: number;
    os: number;
    cliente: string;
    dinheiro: number;
    cartao: number;
    pix: number;
    total: number;
    cancelada?: boolean;
  }>;
}

interface FechamentoVendaView {
  pedidoId: number;
  os: number;
  osStr: string;
  cliente: string;
  dinheiro: number;
  cartao: number;
  pix: number;
  total: number;
  cancelada?: boolean;
}

function toISODate(d: Date): string {
  const yyyy = d.getFullYear();
  const mm = String(d.getMonth() + 1).padStart(2, '0');
  const dd = String(d.getDate()).padStart(2, '0');
  return `${yyyy}-${mm}-${dd}`;
}

function round2(n: number): number {
  return Math.round((n + Number.EPSILON) * 100) / 100;
}

