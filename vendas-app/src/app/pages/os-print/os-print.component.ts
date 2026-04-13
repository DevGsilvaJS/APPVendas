import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { apiBaseUrl } from '../../config/api-url';

@Component({
  selector: 'app-os-print',
  standalone: true,
  imports: [CommonModule, RouterLink, ButtonModule],
  templateUrl: './os-print.component.html',
  styleUrl: './os-print.component.css',
})
export class OsPrintComponent {
  private readonly apiBase = apiBaseUrl;

  carregando = true;
  venda: VendaDetalheDto | null = null;
  loja: LojaDto | null = null;
  erro: string | null = null;

  constructor(private readonly route: ActivatedRoute, private readonly http: HttpClient) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id') ?? 0);
    if (!id) {
      this.erro = 'O.S inválida';
      this.carregando = false;
      return;
    }

    this.http.get<VendaDetalheDto>(`${this.apiBase}/vendas/${id}`).subscribe({
      next: (resp) => {
        this.venda = resp;
        this.tryAutoPrint();
      },
      error: (err) => {
        this.erro = err?.error?.message ?? 'Erro ao carregar venda';
        this.carregando = false;
      },
    });

    this.http.get<LojaDto | null>(`${this.apiBase}/lojas/preferida`).subscribe({
      next: (resp) => {
        this.loja = resp;
      },
      error: () => {
        this.loja = null;
      },
    });
  }

  imprimir(): void {
    const v = this.venda;
    const tituloAnterior = document.title;
    if (v) {
      document.title = this.tituloDocumentoParaPdf(v);
    }

    const restaurarTitulo = (): void => {
      document.title = tituloAnterior;
    };

    window.addEventListener('afterprint', restaurarTitulo, { once: true });

    window.print();
  }

  /** Nome sugerido ao salvar como PDF (nº da O.S + cliente), sem caracteres inválidos em arquivo. */
  private tituloDocumentoParaPdf(v: VendaDetalheDto): string {
    const n = v.pedNumero ?? 0;
    const cliente = this.sanitizarSegmentoNomeArquivo(v.cliente ?? '');
    return `OS-${n}-${cliente}`;
  }

  private sanitizarSegmentoNomeArquivo(s: string): string {
    const limpo = s
      .replace(/[<>:"/\\|?*\u0000-\u001f]/g, '')
      .replace(/\s+/g, ' ')
      .trim()
      .slice(0, 120);
    return limpo || 'Cliente';
  }

  formatBRL(valor: number): string {
    return (valor ?? 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
  }

  formatDateBR(iso: string | null | undefined): string {
    if (!iso) return '-';
    // ISO DateOnly vindo do backend costuma ser "YYYY-MM-DD"
    const [y, m, d] = String(iso).slice(0, 10).split('-');
    if (!y || !m || !d) return String(iso);
    return `${d}/${m}/${y}`;
  }

  /** Data/hora do lançamento do pagamento (VpeDataCadastro). */
  formatDataPagamento(iso: string | null | undefined): string {
    if (!iso) return '-';
    const d = new Date(iso);
    if (!Number.isFinite(d.getTime())) return '-';
    return d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' });
  }

  labelFormaPagamento(p: VendaPagamentoLinha): string {
    const forma = String(p.formaPagamento ?? '').trim();
    const n = Number(p.numeroParcela ?? 1);
    if (!forma) return '-';
    if (Number.isFinite(n) && n > 1) return `${forma} (${n}x)`;
    return forma;
  }

  get totalPago(): number {
    const p = this.venda?.pagamentos ?? [];
    return p.reduce((acc, x) => acc + Number(x.valor ?? 0), 0);
  }

  get saldoPagar(): number {
    const total = Number(this.venda?.totalLiquido ?? 0);
    return Math.max(0, total - this.totalPago);
  }

  /** Todos os itens da venda marcados como entregues (para exibir data da entrega). */
  get todosItensEntregues(): boolean {
    const it = this.venda?.itens ?? [];
    return (
      it.length > 0 &&
      it.every((i) => {
        const e = (i as { entregue?: boolean; Entregue?: boolean }).entregue ?? (i as { Entregue?: boolean }).Entregue;
        return e === true;
      })
    );
  }

  /** Data da entrega efetiva: quando todos os itens foram entregues e há data registrada (PedDtEntrega). */
  get exibirDataEntregaEfetiva(): boolean {
    return this.todosItensEntregues && !!this.venda?.previsaoEntrega;
  }

  private tryAutoPrint(): void {
    // pequena espera para o DOM renderizar
    this.carregando = false;
    setTimeout(() => {
      // Não forço o print automaticamente pra não atrapalhar; fica no botão.
    }, 50);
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

interface VendaPagamentoLinha {
  id: number;
  meioPagamento: string;
  formaPagamento: string;
  numeroParcela: number;
  valor: number;
  dataInsercao?: string;
}

interface VendaDetalheDto {
  id: number;
  pedNumero: number;
  clienteId: number;
  cliente: string;
  clienteCelular?: string | null;
  clienteDataNascimento?: string | null;
  data: string; // YYYY-MM-DD
  previsaoEntrega: string | null;
  valor: number;
  desconto: number;
  totalLiquido: number;
  itens: Array<{
    id: number;
    descricao: string;
    quantidade: number;
    valorUnitario: number;
    valorTotal: number;
    entregue: boolean;
  }>;
  pagamentos: VendaPagamentoLinha[];
  receita: any | null;
}

