import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { finalize, Observable } from 'rxjs';

import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DropdownModule } from 'primeng/dropdown';
import { InputMaskModule } from 'primeng/inputmask';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { TabViewModule } from 'primeng/tabview';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { MenuModule } from 'primeng/menu';
import { CheckboxModule } from 'primeng/checkbox';
import { ConfirmationService, MenuItem, MessageService } from 'primeng/api';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { CalendarModule } from 'primeng/calendar';
import { ReceitaComponent, ReceitaModel } from '../receita/receita.component';
import { apiBaseUrl } from '../../config/api-url';

@Component({
  selector: 'app-vendas',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    TableModule,
    ButtonModule,
    DialogModule,
    DropdownModule,
    InputTextModule,
    InputMaskModule,
    InputNumberModule,
    TabViewModule,
    ToastModule,
    TooltipModule,
    MenuModule,
    CheckboxModule,
    ConfirmDialogModule,
    CalendarModule,
    ReceitaComponent,
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './vendas.component.html',
  styleUrl: './vendas.component.css',
})
export class VendasComponent implements OnInit, OnDestroy {
  private readonly apiBase = apiBaseUrl;

  /** Persiste listagem + filtros ao trocar de rota (ex.: impressão O.S) ou fechar aba. */
  private readonly VENDAS_UI_STORAGE_KEY = 'appvendas-vendas-listagem-ui';

  vendas: Venda[] = [];
  carregandoVendas = false;
  carregandoEdicao = false;
  carregandoOs = false;

  activeTabIndex = 0; // 0 = Listagem, 1 = Cadastro
  editandoId: number | null = null;

  vendaSearchField: 'cliente' | 'data' | 'pedNumero' = 'cliente';
  vendaSearchQuery = '';
  readonly vendaSearchFields = [
    { label: 'Nome do cliente', value: 'cliente' as const },
    { label: 'Data da venda', value: 'data' as const },
    { label: 'Número da O.S', value: 'pedNumero' as const },
  ];

  clientes: Cliente[] = [{ id: 1, nome: 'Cliente Exemplo', celular: '' }];
  clientePesquisaNome = '';
  clientesEncontrados: Cliente[] = [];
  modalPesquisaClienteAberta = false;
  modalCadastroClienteAberta = false;
  clienteNovoNome = '';
  clienteNovoCelular = '';
  clienteNovoDataNascimento = '';
  clienteSelecionado: Cliente | null = null;
  modalCadastroReceitaAberta = false;
  receita: ReceitaModel | null = null;
  receitas: ReceitaVendaListItem[] = [];
  receitaSelecionadaId: number | null = null;
  carregandoReceitas = false;
  salvandoReceita = false;
  salvandoClienteNovo = false;
  /** PUT automático ao remover pagamento em venda já salva. */
  salvandoAlteracaoRapida = false;

  opcoesMenu: MenuItem[] = [];
  private vendaMenuRef: Venda | null = null;
  private abrirReceitaAposCarregarEdicao = false;

  itens: VendaItem[] = [];
  itemProduto = '';
  itemQuantidade: number | null = 1;
  itemValorUnitario: number | null = null;

  meiosPagamento: MeioPagamento[] = [];

  pagamentos: VendaPagamento[] = [];
  modalEntregaAberta = false;
  entregaVendaId: number | null = null;
  entregaItens: Array<{ id: number; descricao: string; quantidade: number; entregue: boolean }> = [];
  salvandoEntrega = false;
  pagamentoMeioId: number | null = null;
  pagamentoFormaId: number | null = null;
  pagamentoValor: number | null = null;
  /** Data do lançamento do próximo pagamento. */
  pagamentoDataLancamento: Date = new Date();
  /** Data da entrega efetiva no modal (quando todos os itens ficarem entregues). */
  entregaDataEntrega: Date = new Date();

  readonly form = this.fb.group({
    pedNumero: [null as number | null, [Validators.required, Validators.min(1)]],
    clienteId: [null as number | null, [Validators.required, Validators.min(1)]],
    cliente: ['', [Validators.required]],
    data: [this.today(), [Validators.required]],
    previsaoEntrega: [null as string | null],
    valor: [0, [Validators.required, Validators.min(0)]], // calculado pelos itens
    desconto: [0, [Validators.min(0)]],
    descontoPercent: [0, [Validators.min(0), Validators.max(100)]],
  });

  private syncingDiscount = false;
  private descontoSource: 'valor' | 'percent' = 'valor';

  constructor(
    private readonly fb: FormBuilder,
    private readonly messageService: MessageService,
    private readonly confirmationService: ConfirmationService,
    private readonly http: HttpClient,
    private readonly router: Router
  ) {
    this.form.controls.desconto.valueChanges.subscribe((v) => {
      if (this.syncingDiscount) return;
      this.descontoSource = 'valor';
      this.syncFromDescontoValor(Number(v ?? 0));
    });

    this.form.controls.descontoPercent.valueChanges.subscribe((v) => {
      if (this.syncingDiscount) return;
      this.descontoSource = 'percent';
      this.syncFromDescontoPercent(Number(v ?? 0));
    });
  }

  ngOnInit(): void {
    this.carregarMeiosPagamento();
    this.restaurarListagemPersistida();
  }

  ngOnDestroy(): void {
    this.persistirListagem();
  }

  /** Grava grid atual e campos de pesquisa (sessionStorage). */
  private persistirListagem(): void {
    try {
      const payload = {
        vendas: this.vendas,
        vendaSearchField: this.vendaSearchField,
        vendaSearchQuery: this.vendaSearchQuery,
      };
      sessionStorage.setItem(this.VENDAS_UI_STORAGE_KEY, JSON.stringify(payload));
    } catch {
      /* quota / modo privado */
    }
  }

  /** Restaura após voltar da impressão ou reentrar em Vendas. Listagem sempre na aba 0. */
  private restaurarListagemPersistida(): void {
    try {
      const raw = sessionStorage.getItem(this.VENDAS_UI_STORAGE_KEY);
      if (!raw) return;
      const s = JSON.parse(raw) as {
        vendas?: Venda[];
        vendaSearchField?: string;
        vendaSearchQuery?: string;
      };
      if (!s || !Array.isArray(s.vendas)) return;
      this.vendas = s.vendas;
      if (s.vendaSearchField === 'cliente' || s.vendaSearchField === 'data' || s.vendaSearchField === 'pedNumero') {
        this.vendaSearchField = s.vendaSearchField;
      }
      if (typeof s.vendaSearchQuery === 'string') {
        this.vendaSearchQuery = s.vendaSearchQuery;
      }
      this.activeTabIndex = 0;
    } catch {
      /* JSON inválido */
    }
  }

  private carregarMeiosPagamento(): void {
    this.http.get<MeioPagamento[]>(`${this.apiBase}/meios-pagamento`, { params: { somenteAtivos: true } }).subscribe({
      next: (resp) => {
        this.meiosPagamento = (resp ?? []).map((m) => ({
          ...m,
          formas: (m.formas ?? []).map((f) => ({
            ...f,
            label: f.numeroParcela > 1 ? `${f.descricao} ${f.numeroParcela}x` : f.descricao,
          })),
        }));
      },
      error: () => {
        this.meiosPagamento = [];
        this.messageService.add({ severity: 'error', summary: 'Erro ao carregar formas de pagamento' });
      },
    });
  }

  abrirCadastro(): void {
    this.editandoId = null;
    this.itens = [];
    this.itemProduto = '';
    this.itemQuantidade = 1;
    this.itemValorUnitario = null;
    this.clientePesquisaNome = '';
    this.clientesEncontrados = [];
    this.modalPesquisaClienteAberta = false;
    this.modalCadastroClienteAberta = false;
    this.clienteNovoNome = '';
    this.clienteNovoCelular = '';
    this.clienteNovoDataNascimento = '';
    this.clienteSelecionado = null;
    this.modalCadastroReceitaAberta = false;
    this.receita = null;
    this.pagamentos = [];
    this.pagamentoMeioId = null;
    this.pagamentoFormaId = null;
    this.pagamentoValor = null;
    this.pagamentoDataLancamento = new Date();
    // Mantém filtros da listagem visíveis (grid não “some” ao abrir nova venda)
    this.form.reset({
      pedNumero: null,
      clienteId: null,
      cliente: '',
      data: this.today(),
      valor: 0,
      desconto: 0,
      descontoPercent: 0,
    });
    this.form.controls.pedNumero.disable({ emitEvent: false });
    this.descontoSource = 'valor';
    this.activeTabIndex = 1;
    this.carregarProximoOs();
  }

  private carregarProximoOs(): void {
    if (this.carregandoOs) return;
    this.carregandoOs = true;
    this.http.get<number>(`${this.apiBase}/vendas/next-os`).pipe(finalize(() => (this.carregandoOs = false))).subscribe({
      next: (n) => {
        const pedNumero = Number(n ?? 0);
        if (Number.isFinite(pedNumero) && pedNumero > 0) {
          this.form.controls.pedNumero.setValue(pedNumero, { emitEvent: false });
        } else {
          this.form.controls.pedNumero.setValue(this.nextPedNumero(), { emitEvent: false });
        }
      },
      error: () => {
        this.form.controls.pedNumero.setValue(this.nextPedNumero(), { emitEvent: false });
      },
    });
  }

  editar(venda: Venda): void {
    this.carregarVendaParaEdicao(venda.id);
  }

  private carregarVendaParaEdicao(vendaId: number): void {
    if (this.carregandoEdicao) return;

    this.carregandoEdicao = true;
    this.http
      .get<VendaDetalheDto>(`${this.apiBase}/vendas/${vendaId}`)
      .pipe(finalize(() => (this.carregandoEdicao = false)))
      .subscribe({
        next: (dto) => {
          this.editandoId = dto.id;

          this.itens = (dto.itens ?? []).map((i) => ({
            pitId: Number(i.id),
            produto: i.descricao,
            quantidade: Number(i.quantidade ?? 0),
            valorUnitario: Number(i.valorUnitario ?? 0),
            valorTotal: Number(i.valorTotal ?? 0),
          }));

          this.pagamentos = (dto.pagamentos ?? []).map((p) => ({
            meioId: p.meioPagamentoId,
            meioDescricao: p.meioPagamento,
            formaId: p.formaPagamentoId,
            formaDescricao: p.numeroParcela > 1 ? `${p.formaPagamento} ${p.numeroParcela}x` : p.formaPagamento,
            valor: Number(p.valor ?? 0),
            dataInsercao: p.dataInsercao,
          }));

          this.clienteSelecionado = dto.clienteId
            ? {
                id: dto.clienteId,
                nome: dto.cliente,
                celular: dto.clienteCelular ?? '',
                dataNascimento: dto.clienteDataNascimento ?? null,
              }
            : null;
          this.clientesEncontrados = [];
          this.modalPesquisaClienteAberta = false;
          this.modalCadastroClienteAberta = false;
          this.clienteNovoNome = '';
          this.clienteNovoCelular = '';
          this.clienteNovoDataNascimento = '';

          this.modalCadastroReceitaAberta = false;
          this.receita = (dto as any).receita ? ((dto as any).receita as unknown as ReceitaModel) : null;
          this.receitaSelecionadaId = null;
          this.receitas = [];

          this.pagamentoMeioId = null;
          this.pagamentoFormaId = null;
          this.pagamentoValor = null;
          this.pagamentoDataLancamento = new Date();

          this.form.reset({
            pedNumero: dto.pedNumero,
            clienteId: dto.clienteId,
            cliente: dto.cliente,
            data: String(dto.data ?? this.today()),
            previsaoEntrega: (dto as any).previsaoEntrega ? String((dto as any).previsaoEntrega) : null,
            valor: Number(dto.valor ?? 0),
            desconto: Number(dto.desconto ?? 0),
            descontoPercent: 0,
          });
          this.form.controls.pedNumero.disable({ emitEvent: false });
          this.descontoSource = 'valor';
          this.syncFromDescontoValor(Number(dto.desconto ?? 0));

          this.activeTabIndex = 1;
          this.syncValorPagamentoComSaldo();

          if (this.abrirReceitaAposCarregarEdicao) {
            this.abrirReceitaAposCarregarEdicao = false;
            this.abrirCadastroReceita();
          }
        },
        error: (err) => {
          const msg = err?.error?.message ?? 'Erro ao carregar venda para edição';
          this.messageService.add({ severity: 'error', summary: msg });
        },
      });
  }

  pesquisarVendas(): void {
    if (this.carregandoVendas) return;

    const qRaw = String(this.vendaSearchQuery ?? '');
    const q = qRaw.trim();
    if (!q) {
      this.vendas = [];
      this.persistirListagem();
      this.messageService.add({ severity: 'warn', summary: 'Digite algo para pesquisar (use % para trazer tudo)' });
      return;
    }

    const params: Record<string, string> = { campo: this.vendaSearchField, q };
    if (this.vendaSearchField === 'data' && q !== '%') {
      const iso = this.tryParseToISODate(q);
      if (iso) params['q'] = iso;
    }

    this.carregandoVendas = true;
    this.http
      .get<VendaListItemDto[]>(`${this.apiBase}/vendas`, { params })
      .pipe(finalize(() => (this.carregandoVendas = false)))
      .subscribe({
        next: (resp) => {
          const list = resp ?? [];
          this.vendas = list.map((v) => ({
            id: v.id,
            pedNumero: v.pedNumero,
            cliente: v.cliente,
            data: String(v.data ?? ''),
            valor: Number(v.valor ?? 0),
            desconto: Number(v.desconto ?? 0),
            saldo: Number(v.saldo ?? 0),
            statusVenda: (v.statusVenda as any) ?? (Number(v.saldo ?? 0) <= 0 ? 'RECEBIDA' : 'PENDENTE'),
            entregaStatus: (v.statusEntrega as any) ?? 'PENDENTE',
            entregueEm: v.dataEntrega ?? null,
          }));
          this.persistirListagem();
        },
        error: (err) => {
          this.vendas = [];
          this.persistirListagem();
          const msg = err?.error?.message ?? 'Erro ao pesquisar vendas';
          this.messageService.add({ severity: 'error', summary: msg });
        },
      });
  }

  onVendaSearchFieldChange(): void {
    if (this.vendaSearchField === 'data') {
      this.vendaSearchQuery = this.formatVendaSearchDate(this.vendaSearchQuery);
    }
  }

  onVendaSearchQueryInput(rawValue: string): void {
    if (this.vendaSearchField !== 'data') return;
    this.vendaSearchQuery = this.formatVendaSearchDate(rawValue);
  }

  private formatVendaSearchDate(value: string): string {
    const raw = String(value ?? '');
    const trimmed = raw.trim();
    if (!trimmed) return '';

    // mantém o curinga para "trazer tudo"
    if (trimmed === '%' || trimmed.includes('%')) return trimmed;

    const digits = raw.replace(/\D/g, '').slice(0, 8); // ddMMyyyy
    if (!digits) return '';

    const dd = digits.slice(0, 2);
    const mm = digits.slice(2, 4);
    const yyyy = digits.slice(4, 8);

    if (digits.length <= 2) return dd;
    if (digits.length <= 4) return `${dd}/${mm}`;
    return `${dd}/${mm}/${yyyy}`;
  }

  private tryParseToISODate(value: string): string | null {
    const s = String(value ?? '').trim();
    if (!s) return null;

    // aceita yyyy-mm-dd
    const iso = s.match(/^(\d{4})-(\d{2})-(\d{2})$/);
    if (iso) return `${iso[1]}-${iso[2]}-${iso[3]}`;

    // aceita dd/mm/yyyy (ou dd-mm-yyyy)
    const br = s.match(/^(\d{2})[\/\-](\d{2})[\/\-](\d{4})$/);
    if (!br) return null;
    const dd = br[1], mm = br[2], yyyy = br[3];
    return `${yyyy}-${mm}-${dd}`;
  }

  adicionarItem(): void {
    const produto = this.itemProduto.trim().toUpperCase();
    const quantidade = Number(this.itemQuantidade ?? 0);
    const valorUnitario = Number(this.itemValorUnitario ?? 0);

    if (!produto) {
      this.messageService.add({ severity: 'warn', summary: 'Informe o produto' });
      return;
    }
    if (!Number.isFinite(quantidade) || quantidade <= 0) {
      this.messageService.add({ severity: 'warn', summary: 'Quantidade inválida' });
      return;
    }
    if (!Number.isFinite(valorUnitario) || valorUnitario <= 0) {
      this.messageService.add({ severity: 'warn', summary: 'Valor inválido' });
      return;
    }

    const valorTotal = quantidade * valorUnitario;
    this.itens = [{ produto, quantidade, valorUnitario, valorTotal }, ...this.itens];

    this.itemProduto = '';
    this.itemQuantidade = 1;
    this.itemValorUnitario = null;

    this.recalcularValorPelosItens();
  }

  /** Só permite excluir linha de produto se não houver pagamentos (regra alinhada ao backend). */
  get podeRemoverItemDoPedido(): boolean {
    return this.pagamentos.length === 0;
  }

  removerItem(index: number): void {
    if (!this.podeRemoverItemDoPedido) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Remova todos os pagamentos antes de excluir itens da venda.',
      });
      return;
    }
    this.itens = this.itens.filter((_, i) => i !== index);
    this.recalcularValorPelosItens();
  }

  get totalItens(): number {
    return this.itens.reduce((acc, i) => acc + i.valorTotal, 0);
  }

  get totalPagamentos(): number {
    return this.pagamentos.reduce((acc, p) => acc + p.valor, 0);
  }

  get totalLiquido(): number {
    const valor = Number(this.form.value.valor ?? 0);
    const desconto = Number(this.form.value.desconto ?? 0);
    return Math.max(0, valor - desconto);
  }

  get saldoPagar(): number {
    return Math.max(0, this.totalLiquido - this.totalPagamentos);
  }

  get podeAdicionarPagamento(): boolean {
    return Number(this.form.value.clienteId ?? 0) > 0 && this.itens.length > 0;
  }

  private syncValorPagamentoComSaldo(): void {
    if (!this.podeAdicionarPagamento) {
      this.pagamentoValor = null;
      return;
    }

    const saldo = Number(this.saldoPagar ?? 0);
    if (!Number.isFinite(saldo) || saldo <= 0) {
      this.pagamentoValor = null;
      return;
    }

    const atual = this.pagamentoValor;
    const n = Number(atual ?? NaN);

    if (atual == null || !Number.isFinite(n) || n <= 0) {
      this.pagamentoValor = saldo;
      return;
    }

    if (n > saldo) this.pagamentoValor = saldo;
  }

  get formasDisponiveis(): FormaPagamento[] {
    const meio = this.meiosPagamento.find((m) => m.id === this.pagamentoMeioId);
    return (meio?.formas ?? []).filter((f) => f.status === 1);
  }

  pesquisarCliente(): void {
    const q = this.clientePesquisaNome.trim().toLowerCase();
    if (!q) {
      this.messageService.add({ severity: 'warn', summary: 'Digite o nome do cliente' });
      return;
    }
    this.http
      .get<ClienteApiRow[]>(`${this.apiBase}/clientes`, { params: { nome: this.clientePesquisaNome.trim() } })
      .subscribe({
        next: (resp) => {
          this.clientesEncontrados = (resp ?? []).map((c) => this.normalizarClienteBusca(c));
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Erro ao pesquisar clientes' });
        },
      });
  }

  abrirModalPesquisaCliente(): void {
    this.clientePesquisaNome = '';
    this.clientesEncontrados = [];
    this.modalPesquisaClienteAberta = true;
  }

  selecionarCliente(cliente: Cliente): void {
    this.clienteSelecionado = cliente;
    this.form.patchValue({ clienteId: cliente.id, cliente: cliente.nome });
    this.modalPesquisaClienteAberta = false;
    this.syncValorPagamentoComSaldo();
    this.messageService.add({ severity: 'success', summary: 'Cliente selecionado' });
  }

  abrirCadastroCliente(): void {
    this.clienteNovoNome = this.clientePesquisaNome.trim();
    this.clienteNovoCelular = '';
    this.clienteNovoDataNascimento = '';
    this.modalPesquisaClienteAberta = false;
    this.modalCadastroClienteAberta = true;
  }

  salvarClienteNovo(): void {
    if (this.salvandoClienteNovo) return;
    const nome = this.clienteNovoNome.trim().toUpperCase();
    const celular = this.clienteNovoCelular.trim();
    const dn = String(this.clienteNovoDataNascimento ?? '').trim();

    if (!nome) {
      this.messageService.add({ severity: 'warn', summary: 'Informe o nome do cliente' });
      return;
    }

    const body: { nome: string; celular?: string; dataNascimento?: string } = { nome };
    if (celular) body.celular = celular;
    if (dn) body.dataNascimento = dn;

    this.salvandoClienteNovo = true;
    this.http
      .post<ClienteApiRow>(`${this.apiBase}/clientes`, body)
      .pipe(finalize(() => (this.salvandoClienteNovo = false)))
      .subscribe({
        next: (resp) => {
          const cliente = this.normalizarClienteBusca(resp);
          this.clienteSelecionado = cliente;
          this.form.patchValue({ clienteId: cliente.id, cliente: cliente.nome });
          this.modalCadastroClienteAberta = false;
          this.modalPesquisaClienteAberta = false;
          this.messageService.add({ severity: 'success', summary: 'Cliente adicionado' });
        },
        error: (err) => {
          const msg = err?.error?.message ?? 'Erro ao adicionar cliente';
          this.messageService.add({ severity: 'error', summary: msg });
        },
      });
  }

  private normalizarClienteBusca(c: ClienteApiRow): Cliente {
    const id = Number(c.id ?? 0);
    const nome = String(c.nome ?? '');
    const celular = c.celular == null ? '' : String(c.celular);
    const rawDn = c.dataNascimento;
    const dataNascimento = rawDn == null || rawDn === '' ? null : String(rawDn);
    return { id, nome, celular, dataNascimento };
  }

  abrirCadastroReceita(): void {
    if (this.carregandoEdicao) {
      this.messageService.add({ severity: 'info', summary: 'Aguarde o carregamento da venda…' });
      return;
    }

    const raw = this.form.getRawValue();
    const clienteId = Number(raw.clienteId ?? 0);
    if (!clienteId || clienteId <= 0) {
      this.messageService.add({ severity: 'warn', summary: 'Selecione um cliente para inserir a receita' });
      return;
    }

    this.modalCadastroReceitaAberta = true;

    // Venda já salva: sempre recarrega o grid de receitas gravadas no servidor
    if (this.editandoId != null) {
      this.carregarReceitasVenda(this.editandoId);
    } else {
      // Venda nova: receita fica em memória e vai no payload do POST /vendas
      this.receitas = [];
      // Se já existe rascunho, seleciona a linha "pendente" no grid
      this.receitaSelecionadaId = this.receita ? -1 : null;
    }
  }

  /** Cliente no cadastro: usa getRawValue para não depender só de `form.value` (controles desabilitados somem do .value). */
  get nomeClienteCadastro(): string {
    return String(this.form.getRawValue().cliente ?? '').trim();
  }

  /** Habilita "Adicionar Receita" quando já existe cliente (id) e a edição terminou de carregar. */
  get podeAdicionarReceita(): boolean {
    if (this.carregandoEdicao) return false;
    const id = Number(this.form.getRawValue().clienteId ?? 0);
    return id > 0;
  }

  cancelarReceita(): void {
    this.modalCadastroReceitaAberta = false;
  }

  salvarReceita(model: ReceitaModel): void {
    // Venda nova: salva localmente (vai junto no POST /vendas)
    if (this.editandoId == null) {
      this.receita = model;
      this.receitaSelecionadaId = -1;
      this.messageService.add({ severity: 'success', summary: 'Receita adicionada à venda (será gravada ao salvar)' });
      return;
    }

    if (this.salvandoReceita) return;
    this.salvandoReceita = true;

    const payload = { model };
    const vendaId = this.editandoId;
    const recId = this.receitaSelecionadaId;

    const req$ = (
      recId != null && recId > 0
        ? this.http.put<void>(`${this.apiBase}/vendas/${vendaId}/receitas/${recId}`, payload)
        : this.http.post<ReceitaVendaCreated>(`${this.apiBase}/vendas/${vendaId}/receitas`, payload)
    ) as Observable<unknown>;

    req$.pipe(finalize(() => (this.salvandoReceita = false))).subscribe({
      next: () => {
        const atualizou = recId != null && recId > 0;
        this.messageService.add({ severity: 'success', summary: atualizou ? 'Receita atualizada' : 'Receita criada' });
        this.receita = null;
        this.receitaSelecionadaId = null;
        this.carregarReceitasVenda(vendaId);
      },
      error: (err: unknown) => {
        const httpErr = err as { error?: { message?: string } };
        const msg = httpErr?.error?.message ?? 'Erro ao salvar receita';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }

  carregarReceitasVenda(vendaId: number): void {
    this.carregandoReceitas = true;

    this.http
      .get<unknown[]>(`${this.apiBase}/vendas/${vendaId}/receitas`)
      .pipe(finalize(() => (this.carregandoReceitas = false)))
      .subscribe({
        next: (list) => {
          const rows = (list ?? []).map((x) => this.normalizarReceitaVendaItemApi(x));
          this.receitas = rows;
          this.aplicarSelecaoAposCarregarReceitas(rows);
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Erro ao carregar receitas' });
        },
      });
  }

  private normalizarReceitaVendaItemApi(x: unknown): ReceitaVendaListItem {
    const o = x as Record<string, unknown>;
    return {
      id: Number(o['id'] ?? o['Id'] ?? 0),
      dataCadastro: String(o['dataCadastro'] ?? o['DataCadastro'] ?? ''),
      model: o['model'] ?? o['Model'],
    };
  }

  /** Mantém a seleção se ainda existir; senão carrega a primeira receita no formulário. */
  private aplicarSelecaoAposCarregarReceitas(rows: ReceitaVendaListItem[]): void {
    if (rows.length === 0) {
      this.receitaSelecionadaId = null;
      this.receita = null;
      return;
    }
    const ids = new Set(rows.map((r) => r.id));
    const sel = this.receitaSelecionadaId;
    if (sel != null && sel > 0 && ids.has(sel)) {
      const cur = rows.find((r) => r.id === sel)!;
      this.receita = cur.model as unknown as ReceitaModel;
      return;
    }
    const first = rows[0];
    this.receitaSelecionadaId = first.id;
    this.receita = first.model as unknown as ReceitaModel;
  }

  selecionarReceitaVenda(row: ReceitaGridRow): void {
    if (row.kind === 'pendente') {
      this.receitaSelecionadaId = -1;
      return;
    }
    this.receitaSelecionadaId = row.id;
    this.receita = row.model as unknown as ReceitaModel;
  }

  /** Linhas do grid à esquerda do formulário: API (venda gravada) ou rascunho (venda nova). */
  get receitasGridRows(): ReceitaGridRow[] {
    if (this.editandoId != null) {
      return (this.receitas ?? []).map((r) => ({
        kind: 'api' as const,
        id: r.id,
        dataCadastro: String(r.dataCadastro ?? ''),
        model: r.model,
      }));
    }
    if (this.receita) {
      return [{ kind: 'pendente' as const, id: -1, dataCadastro: null }];
    }
    return [];
  }

  isReceitaGridRowActive(row: ReceitaGridRow): boolean {
    if (row.kind === 'pendente') return this.receitaSelecionadaId === -1;
    return this.receitaSelecionadaId === row.id;
  }

  receitaGridIdLabel(row: ReceitaGridRow): string {
    return row.kind === 'pendente' ? '—' : String(row.id);
  }

  receitaGridDataLabel(row: ReceitaGridRow): string {
    if (row.kind === 'pendente') {
      return 'Ao salvar a venda';
    }
    return this.formatDateTimeBR(row.dataCadastro);
  }

  novaReceitaVenda(): void {
    this.receitaSelecionadaId = null;
    this.receita = null;
  }

  removerReceitaSelecionada(): void {
    if (this.receitaSelecionadaId == null) return;
    if (this.salvandoReceita) return;

    // Venda nova: remove apenas o rascunho em memória
    if (this.editandoId == null) {
      if (this.receitaSelecionadaId !== -1) return;
      this.receita = null;
      this.receitaSelecionadaId = null;
      this.messageService.add({ severity: 'info', summary: 'Receita removida da venda (ainda não gravada)' });
      return;
    }

    const vendaId = this.editandoId;
    const recId = this.receitaSelecionadaId;
    this.salvandoReceita = true;

    this.http
      .delete<void>(`${this.apiBase}/vendas/${vendaId}/receitas/${recId}`)
      .pipe(finalize(() => (this.salvandoReceita = false)))
      .subscribe({
        next: () => {
          this.messageService.add({ severity: 'success', summary: 'Receita removida' });
          this.receitaSelecionadaId = null;
          this.receita = null;
          this.carregarReceitasVenda(vendaId);
        },
        error: (err) => {
          const msg = err?.error?.message ?? 'Erro ao remover receita';
          this.messageService.add({ severity: 'error', summary: msg });
        },
      });
  }

  abrirMenuOpcoes(event: Event, venda: Venda, menu: any): void {
    this.vendaMenuRef = venda;
    this.opcoesMenu = [
      {
        label: 'Imprimir O.S',
        icon: 'pi pi-print',
        command: () => this.vendaMenuRef && this.imprimirOs(this.vendaMenuRef),
      },
      {
        label: 'Receitas',
        icon: 'pi pi-file',
        command: () => {
          if (!this.vendaMenuRef) return;
          this.abrirReceitaAposCarregarEdicao = true;
          this.carregarVendaParaEdicao(this.vendaMenuRef.id);
        },
      },
      { separator: true },
      {
        label: 'Entrega / marcar itens',
        icon: 'pi pi-check-circle',
        disabled: !this.permiteEntrega(venda),
        command: () => this.vendaMenuRef && this.entregarOs(this.vendaMenuRef),
      },
      {
        label: 'Remover entrega',
        icon: 'pi pi-undo',
        disabled: !venda.entregueEm || !this.permiteEntrega(venda),
        command: () => this.vendaMenuRef && this.removerEntrega(this.vendaMenuRef),
      },
      { separator: true },
      {
        label: 'Editar',
        icon: 'pi pi-pencil',
        command: () => this.vendaMenuRef && this.editar(this.vendaMenuRef),
      },
      {
        label: 'Excluir',
        icon: 'pi pi-trash',
        command: () => this.vendaMenuRef && this.confirmarExclusaoVenda(this.vendaMenuRef),
      },
    ];

    menu.toggle(event);
  }

  onMeioPagamentoChange(): void {
    this.pagamentoFormaId = null;

    const meioId = this.pagamentoMeioId;
    if (meioId) {
      const meio = this.meiosPagamento.find((m) => m.id === meioId);
      const formasAtivas = (meio?.formas ?? []).filter((f) => f.status === 1);

      // PIX/DINHEIRO (e qualquer meio com apenas 1 forma ativa): auto-seleciona.
      if (formasAtivas.length === 1) {
        this.pagamentoFormaId = formasAtivas[0].id;
      }
    }

    this.syncValorPagamentoComSaldo();
  }

  adicionarPagamento(): void {
    if (!this.podeAdicionarPagamento) {
      this.messageService.add({ severity: 'warn', summary: 'Selecione um cliente e adicione itens para inserir pagamento' });
      return;
    }

    if (this.editandoId != null && this.salvandoAlteracaoRapida) {
      this.messageService.add({ severity: 'info', summary: 'Aguarde, salvando alteração…' });
      return;
    }

    const meioId = this.pagamentoMeioId;
    const formaId = this.pagamentoFormaId;
    const valor = Number(this.pagamentoValor ?? 0);

    if (!meioId) {
      this.messageService.add({ severity: 'warn', summary: 'Selecione o meio de pagamento' });
      return;
    }
    if (!formaId) {
      this.messageService.add({ severity: 'warn', summary: 'Selecione a forma de pagamento' });
      return;
    }
    if (!Number.isFinite(valor) || valor <= 0) {
      this.messageService.add({ severity: 'warn', summary: 'Informe um valor válido' });
      return;
    }
    if (valor > this.saldoPagar) {
      this.messageService.add({ severity: 'warn', summary: 'Valor maior que o saldo a pagar' });
      return;
    }

    const meio = this.meiosPagamento.find((m) => m.id === meioId)!;
    const forma = meio.formas.find((f) => f.id === formaId)!;

    const dataLan = this.pagamentoDataLancamento instanceof Date ? this.pagamentoDataLancamento : new Date();
    const pagamentosAnteriores = [...this.pagamentos];
    this.pagamentos = [
      {
        meioId,
        meioDescricao: meio.descricao,
        formaId,
        formaDescricao: forma.label ?? forma.descricao,
        valor,
        dataInsercao: dataLan.toISOString(),
      },
      ...this.pagamentos,
    ];

    this.pagamentoMeioId = null;
    this.pagamentoFormaId = null;
    this.pagamentoValor = null;
    this.pagamentoDataLancamento = new Date();
    this.syncValorPagamentoComSaldo();

    if (this.editandoId == null) return;

    this.salvarPagamentosEdicaoNoServidor(pagamentosAnteriores, 'Pagamento adicionado e salvo no banco.');
  }

  removerPagamento(index: number): void {
    if (this.editandoId != null && this.salvandoAlteracaoRapida) {
      this.messageService.add({ severity: 'info', summary: 'Aguarde, salvando alteração…' });
      return;
    }

    const pagamentosAnteriores = [...this.pagamentos];
    this.pagamentos = this.pagamentos.filter((_, i) => i !== index);
    this.syncValorPagamentoComSaldo();

    if (this.editandoId == null) return;

    this.salvarPagamentosEdicaoNoServidor(pagamentosAnteriores, 'Pagamento removido e salvo no banco.');
  }

  /** Em edição: grava lista de pagamentos no BD; se falhar, restaura `pagamentosSeFalhar`. */
  private salvarPagamentosEdicaoNoServidor(pagamentosSeFalhar: VendaPagamento[], mensagemSucesso: string): void {
    const id = this.editandoId;
    if (id == null) return;

    const payload = this.montarPayloadVenda(false);
    if (!payload) {
      this.pagamentos = pagamentosSeFalhar;
      this.syncValorPagamentoComSaldo();
      this.messageService.add({
        severity: 'warn',
        summary: 'Não foi possível salvar. Verifique cliente e itens da venda.',
      });
      return;
    }

    this.salvandoAlteracaoRapida = true;
    this.http
      .put<{ id: number; pedNumero: number; totalBruto: number; desconto: number; totalLiquido: number }>(
        `${this.apiBase}/vendas/${id}`,
        payload
      )
      .pipe(finalize(() => (this.salvandoAlteracaoRapida = false)))
      .subscribe({
        next: (resp) => {
          this.aplicarRespostaApiNaListaVenda(resp);
          this.messageService.add({ severity: 'success', summary: mensagemSucesso });
        },
        error: (err) => {
          this.pagamentos = pagamentosSeFalhar;
          this.syncValorPagamentoComSaldo();
          const msg = err?.error?.message ?? 'Erro ao atualizar pagamentos';
          this.messageService.add({ severity: 'error', summary: msg });
        },
      });
  }

  /** Monta o corpo da API (substitui itens + pagamentos no servidor). */
  private montarPayloadVenda(includeReceita: boolean): Record<string, unknown> | null {
    const raw = this.form.getRawValue();
    const clienteId = Number(raw.clienteId ?? 0);
    if (!clienteId || this.itens.length === 0) return null;

    return {
      clienteId,
      pedNumero: Number(raw.pedNumero ?? 0),
      data: raw.data ? new Date(String(raw.data)) : new Date(),
      previsaoEntrega: raw.previsaoEntrega ? new Date(String(raw.previsaoEntrega)) : null,
      desconto: Number(raw.desconto ?? 0),
      itens: this.itens.map((i) => {
        const linha: {
          descricao: string;
          quantidade: number;
          valorUnitario: number;
          pitId?: number;
        } = {
          descricao: i.produto,
          quantidade: i.quantidade,
          valorUnitario: i.valorUnitario,
        };
        if (i.pitId != null && Number.isFinite(i.pitId)) {
          linha.pitId = i.pitId;
        }
        return linha;
      }),
      pagamentos: this.pagamentos.map((p) => ({
        meioPagamentoId: p.meioId,
        formaPagamentoId: p.formaId,
        valor: p.valor,
        dataLancamento: p.dataInsercao ? new Date(String(p.dataInsercao)) : new Date(),
      })),
      receita: includeReceita ? this.receita : null,
      observacao: null,
    };
  }

  private aplicarRespostaApiNaListaVenda(resp: {
    id: number;
    pedNumero: number;
    totalBruto: number;
    desconto: number;
    totalLiquido: number;
  }): void {
    const raw = this.form.getRawValue();
    const vendaView: Venda = {
      id: resp.id,
      pedNumero: resp.pedNumero,
      clienteId: Number(raw.clienteId),
      cliente: String(raw.cliente ?? ''),
      data: String(raw.data ?? this.today()),
      valor: resp.totalBruto,
      desconto: resp.desconto,
      saldo: Math.max(0, resp.totalLiquido - this.totalPagamentos),
      itens: this.itens.map((i) => ({ ...i })),
      pagamentos: this.pagamentos.map((p) => ({ ...p })),
      receita: this.receita ?? undefined,
    };
    this.vendas = [vendaView, ...this.vendas.filter((v) => v.id !== vendaView.id)];
    this.persistirListagem();
  }

  salvar(): void {
    if (this.form.invalid) return;

    if (!this.form.value.clienteId) {
      this.messageService.add({ severity: 'warn', summary: 'Selecione um cliente' });
      return;
    }

    if (this.itens.length === 0) {
      this.messageService.add({ severity: 'warn', summary: 'Adicione pelo menos 1 item' });
      return;
    }

    const payload = this.montarPayloadVenda(this.editandoId == null);
    if (!payload) return;

    const idEdicao = this.editandoId;
    const req$ =
      idEdicao != null
        ? this.http.put<{ id: number; pedNumero: number; totalBruto: number; desconto: number; totalLiquido: number }>(
            `${this.apiBase}/vendas/${idEdicao}`,
            payload
          )
        : this.http.post<{ id: number; pedNumero: number; totalBruto: number; desconto: number; totalLiquido: number }>(
            `${this.apiBase}/vendas`,
            payload
          );

    req$.subscribe({
      next: (resp) => {
        if (idEdicao == null) {
          this.editandoId = resp.id;
        }
        this.aplicarRespostaApiNaListaVenda(resp);
        this.receita = null;
        this.receitaSelecionadaId = null;
        this.messageService.add({
          severity: 'success',
          summary: idEdicao != null ? 'Venda atualizada' : 'Venda gravada',
        });
        this.activeTabIndex = 1;
        this.abrirCadastroReceita();
      },
      error: (err) => {
        const msg = err?.error?.message ?? 'Erro ao gravar venda';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }

  cancelarCadastro(): void {
    this.voltarParaLista();
  }

  private voltarParaLista(): void {
    this.editandoId = null;
    this.activeTabIndex = 0;
    this.persistirListagem();
  }

  confirmarExclusaoVenda(venda: Venda): void {
    this.confirmationService.confirm({
      header: 'Excluir venda',
      message: 'Deseja realmente excluir a venda? O processo é irreversível.',
      icon: 'pi pi-exclamation-triangle',
      acceptButtonStyleClass: 'p-button-danger',
      acceptLabel: 'Sim, excluir',
      rejectLabel: 'Cancelar',
      accept: () => this.excluir(venda),
    });
  }

  excluir(venda: Venda): void {
    this.http.put(`${this.apiBase}/vendas/${venda.id}/cancelar`, null).subscribe({
      next: () => {
        this.vendas = this.vendas.map((v) => (v.id === venda.id ? { ...v, statusVenda: 'CANCELADA', saldo: 0 } : v));
        this.persistirListagem();
        this.messageService.add({ severity: 'info', summary: 'Venda cancelada' });
      },
      error: (err) => {
        const msg = err?.error?.message ?? 'Erro ao cancelar venda';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }

  imprimirOs(venda: Venda): void {
    if (!venda?.id) return;
    const url = this.router.serializeUrl(this.router.createUrlTree([`/os/${venda.id}/imprimir`]));
    window.open(url, '_blank', 'noopener,noreferrer');
  }


  permiteEntrega(venda: Venda): boolean {
    return venda.statusVenda === 'RECEBIDA';
  }

  entregarOs(venda: Venda): void {
    if (!this.permiteEntrega(venda)) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Só é possível registrar entrega quando a venda estiver RECEBIDA (pagamento integral).',
      });
      return;
    }
    this.abrirModalEntrega(venda.id);
  }

  abrirModalEntrega(vendaId: number): void {
    this.entregaVendaId = vendaId;
    this.modalEntregaAberta = true;
    this.entregaItens = [];
    this.entregaDataEntrega = new Date();

    this.http.get<any>(`${this.apiBase}/vendas/${vendaId}/entrega`).subscribe({
      next: (dto) => {
        const itens = (dto?.itens ?? dto?.Itens ?? []) as Array<any>;
        this.entregaItens = itens.map((i) => ({
          id: Number(i.id ?? i.Id),
          descricao: String(i.descricao ?? i.Descricao ?? ''),
          quantidade: Number(i.quantidade ?? i.Quantidade ?? 0),
          entregue: Boolean(i.entregue ?? i.Entregue),
        }));

        const de = (dto?.dataEntrega ?? dto?.DataEntrega) as string | null | undefined;
        if (de) {
          const parsed = new Date(String(de));
          if (Number.isFinite(parsed.getTime())) this.entregaDataEntrega = parsed;
        }

        this.atualizarEntregaNaLista(dto);
      },
      error: (err) => {
        const msg = err?.error?.message ?? 'Erro ao carregar itens da entrega';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }

  salvarEntrega(): void {
    if (!this.entregaVendaId || this.salvandoEntrega) return;

    const itensEntregues = this.entregaItens.filter((i) => i.entregue).map((i) => i.id);
    this.salvandoEntrega = true;

    this.http
      .put<any>(`${this.apiBase}/vendas/${this.entregaVendaId}/entrega`, {
        itensEntregues,
        dataEntrega: this.entregaDataEntrega.toISOString(),
      })
      .subscribe({
        next: (dto) => {
          this.atualizarEntregaNaLista(dto);
          this.messageService.add({ severity: 'success', summary: 'Entrega atualizada' });
          this.modalEntregaAberta = false;
        },
        error: (err) => {
          const msg = err?.error?.message ?? 'Erro ao salvar entrega';
          this.messageService.add({ severity: 'error', summary: msg });
        },
        complete: () => (this.salvandoEntrega = false),
      });
  }

  removerEntrega(venda: Venda): void {
    if (!this.permiteEntrega(venda)) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Só é possível alterar entrega quando a venda estiver RECEBIDA (pagamento integral).',
      });
      return;
    }
    this.http.put<any>(`${this.apiBase}/vendas/${venda.id}/remover-entrega`, null).subscribe({
      next: (dto) => {
        this.atualizarEntregaNaLista(dto);
        this.messageService.add({ severity: 'info', summary: 'Entrega removida' });
      },
      error: (err) => {
        const msg = err?.error?.message ?? 'Erro ao remover entrega';
        this.messageService.add({ severity: 'error', summary: msg });
      },
    });
  }

  private atualizarEntregaNaLista(dto: any): void {
    const vendaId = Number(dto?.vendaId ?? dto?.VendaId ?? 0);
    if (!vendaId) return;

    const statusEntrega = Number(dto?.statusEntrega ?? dto?.StatusEntrega ?? 0);
    const dataEntrega = (dto?.dataEntrega ?? dto?.DataEntrega ?? null) as string | null;
    const entregaStatusLabel = statusEntrega === 2 ? 'ENTREGUE' : statusEntrega === 1 ? 'PARCIAL' : 'PENDENTE';

    this.vendas = this.vendas.map((v) =>
      v.id === vendaId ? { ...v, entregaStatus: entregaStatusLabel, entregueEm: dataEntrega } : v
    );
    this.persistirListagem();
  }

  formatDateTimeBR(value: string | Date | null | undefined): string {
    if (!value) return '-';
    const d = value instanceof Date ? value : new Date(String(value));
    if (!Number.isFinite(d.getTime())) return String(value);
    return new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' }).format(d);
  }

  formatBRL(value: number): string {
    return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
  }

  formatDateBR(value: string | Date | null | undefined): string {
    if (!value) return '-';

    if (value instanceof Date) {
      return new Intl.DateTimeFormat('pt-BR').format(value);
    }

    const s = String(value);
    const m = s.match(/^(\d{4})-(\d{2})-(\d{2})/);
    if (m) return `${m[3]}/${m[2]}/${m[1]}`;

    const d = new Date(s);
    if (Number.isFinite(d.getTime())) {
      return new Intl.DateTimeFormat('pt-BR').format(d);
    }

    return s;
  }

  private today(): string {
    const d = new Date();
    const mm = String(d.getMonth() + 1).padStart(2, '0');
    const dd = String(d.getDate()).padStart(2, '0');
    return `${d.getFullYear()}-${mm}-${dd}`;
  }

  private nextPedNumero(): number {
    const max = this.vendas.reduce((acc, v) => Math.max(acc, v.pedNumero), 0);
    return max > 0 ? max + 1 : 1001;
  }

  private nextClienteId(): number {
    const max = this.clientes.reduce((acc, c) => Math.max(acc, c.id), 0);
    return max > 0 ? max + 1 : 1;
  }

  private recalcularValorPelosItens(): void {
    this.form.patchValue({ valor: this.totalItens });
    this.syncDiscountOnValorChange();
    this.syncValorPagamentoComSaldo();
  }

  private syncDiscountOnValorChange(): void {
    if (this.syncingDiscount) return;

    const valor = Number(this.form.value.valor ?? 0);
    if (!Number.isFinite(valor) || valor <= 0) {
      this.syncingDiscount = true;
      try {
        this.form.controls.desconto.setValue(0, { emitEvent: false });
        this.form.controls.descontoPercent.setValue(0, { emitEvent: false });
      } finally {
        this.syncingDiscount = false;
      }
      return;
    }

    if (this.descontoSource === 'percent') {
      this.syncFromDescontoPercent(Number(this.form.value.descontoPercent ?? 0));
    } else {
      this.syncFromDescontoValor(Number(this.form.value.desconto ?? 0));
    }
  }

  private syncFromDescontoValor(desconto: number): void {
    const valor = Number(this.form.value.valor ?? 0);
    const descontoNorm = this.normalizeDescontoValor(desconto, valor);
    const percent = valor > 0 ? (descontoNorm / valor) * 100 : 0;

    this.syncingDiscount = true;
    try {
      this.form.controls.desconto.setValue(descontoNorm, { emitEvent: false });
      this.form.controls.descontoPercent.setValue(Number(percent.toFixed(2)), { emitEvent: false });
    } finally {
      this.syncingDiscount = false;
    }
    this.syncValorPagamentoComSaldo();
  }

  private syncFromDescontoPercent(percent: number): void {
    const valor = Number(this.form.value.valor ?? 0);
    const p = this.normalizePercent(percent);
    const desconto = valor > 0 ? (valor * p) / 100 : 0;

    this.syncingDiscount = true;
    try {
      this.form.controls.descontoPercent.setValue(Number(p.toFixed(2)), { emitEvent: false });
      this.form.controls.desconto.setValue(this.normalizeDescontoValor(desconto, valor), { emitEvent: false });
    } finally {
      this.syncingDiscount = false;
    }
    this.syncValorPagamentoComSaldo();
  }

  private normalizePercent(percent: number): number {
    if (!Number.isFinite(percent)) return 0;
    return Math.min(100, Math.max(0, percent));
  }

  private normalizeDescontoValor(desconto: number, valor: number): number {
    if (!Number.isFinite(desconto)) return 0;
    const max = Number.isFinite(valor) && valor > 0 ? valor : 0;
    return Math.min(max, Math.max(0, desconto));
  }
}

interface Venda {
  id: number;
  pedNumero: number; // PEDNUMERO (O.S)
  clienteId?: number;
  cliente: string;
  data: string; // YYYY-MM-DD
  statusVenda?: 'PENDENTE' | 'PARCIAL' | 'RECEBIDA' | 'CANCELADA';
  entregueEm?: string | null;
  entregaStatus?: 'PENDENTE' | 'PARCIAL' | 'ENTREGUE';
  valor: number;
  desconto: number;
  saldo: number;
  itens?: VendaItem[];
  pagamentos?: VendaPagamento[];
  receita?: ReceitaModel;
}

interface ReceitaVendaListItem {
  id: number;
  dataCadastro: string;
  model: unknown;
}

interface ReceitaVendaCreated {
  id: number;
  dataCadastro: string;
  model: unknown;
}

/** Linha do grid de receitas (gravadas na API ou rascunho antes do POST da venda). */
type ReceitaGridRow =
  | { kind: 'api'; id: number; dataCadastro: string; model: unknown }
  | { kind: 'pendente'; id: -1; dataCadastro: null };

interface VendaItem {
  /** ID do item no banco (PitId); ausente em itens novos. */
  pitId?: number;
  produto: string;
  quantidade: number;
  valorUnitario: number;
  valorTotal: number;
}

interface VendaPagamento {
  meioId: number;
  meioDescricao: string;
  formaId: number;
  formaDescricao: string;
  valor: number;
  dataInsercao?: string;
}

interface MeioPagamento {
  id: number;
  descricao: string;
  status: number;
  formas: FormaPagamento[];
}

interface FormaPagamento {
  id: number;
  meioPagamentoId: number;
  descricao: string;
  numeroParcela: number;
  status: number;
  label: string;
}

interface ClienteApiRow {
  id: number;
  nome: string;
  celular?: string | null;
  dataNascimento?: string | null;
}

interface Cliente {
  id: number;
  nome: string;
  celular?: string;
  dataNascimento?: string | null;
}

interface VendaListItemDto {
  id: number;
  pedNumero: number;
  cliente: string;
  data: string; // DateOnly serializa como "YYYY-MM-DD"
  valor: number;
  desconto: number;
  totalLiquido: number;
  saldo: number;
  statusVenda: 'PENDENTE' | 'PARCIAL' | 'RECEBIDA' | 'CANCELADA';
  statusEntrega: 'PENDENTE' | 'PARCIAL' | 'ENTREGUE';
  dataEntrega: string | null;
}

interface VendaDetalheDto {
  id: number;
  pedNumero: number;
  clienteId: number;
  cliente: string;
  clienteCelular?: string | null;
  clienteDataNascimento?: string | null;
  data: string;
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
  pagamentos: Array<{
    id: number;
    meioPagamentoId: number;
    meioPagamento: string;
    formaPagamentoId: number;
    formaPagamento: string;
    numeroParcela: number;
    valor: number;
    dataInsercao: string;
  }>;
}

