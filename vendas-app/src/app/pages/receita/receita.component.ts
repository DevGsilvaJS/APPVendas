import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AccordionModule } from 'primeng/accordion';
import { AutoCompleteModule } from 'primeng/autocomplete';
import { ButtonModule } from 'primeng/button';
import { DropdownModule } from 'primeng/dropdown';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { Subject, merge } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

export interface ReceitaModel {
  longe: ReceitaOlho;
  perto: ReceitaOlho;
  observacoes?: string;
  armacao?: {
    modelo?: string;
    cor?: string;
    medidas?: string;
    ponte?: number | null;
    horizontal?: number | null;
    vertical?: number | null;
    diagonalMaior?: number | null;
  };
}

export interface ReceitaOlho {
  od: ReceitaCampos;
  oe: ReceitaCampos;
}

export interface ReceitaCampos {
  esferico: number | null;
  cilindrico: number | null;
  eixo: number | null;
  dnp: number | null;
  adicao: number | null; // Longe
  altura: number | null; // Perto
  dp: number | null;
}

@Component({
  selector: 'app-receita',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    AutoCompleteModule,
    ButtonModule,
    DropdownModule,
    InputNumberModule,
    InputTextModule,
    AccordionModule,
  ],
  templateUrl: './receita.component.tpl.html',
  styleUrl: './receita.component.css',
})
export class ReceitaComponent implements OnChanges {
  @Input() clienteNome: string | null = null;
  @Input() osNumero: number | null = null;
  @Input() initial: ReceitaModel | null = null;
  /** Somente visualização: formulário desabilitado e sem salvar. */
  @Input() viewOnly = false;

  @Output() cancel = new EventEmitter<void>();
  @Output() save = new EventEmitter<ReceitaModel>();

  readonly dioptriasNum = buildQuarterOptions(-10, 10);
  readonly dioptrias = this.dioptriasNum.map(formatGrau);
  dioptriaSugestoes: string[] = this.dioptrias.slice(0, 20);
  readonly eixos = Array.from({ length: 181 }, (_, i) => i);

  private readonly destroyed$ = new Subject<void>();

  readonly form = this.fb.group({
    longe: this.fb.group({
      od: this.fb.group({
        esferico: [null as string | null],
        cilindrico: [null as string | null],
        eixo: [null as number | null],
        dnp: [null as number | null],
        adicao: [null as string | null],
        dp: [null as number | null],
        altura: [{ value: null as number | null, disabled: true }],
      }),
      oe: this.fb.group({
        esferico: [null as string | null],
        cilindrico: [null as string | null],
        eixo: [null as number | null],
        dnp: [null as number | null],
        adicao: [null as string | null],
        dp: [null as number | null],
        altura: [{ value: null as number | null, disabled: true }],
      }),
    }),
    perto: this.fb.group({
      od: this.fb.group({
        esferico: [null as string | null],
        cilindrico: [null as string | null],
        eixo: [null as number | null],
        dnp: [null as number | null],
        altura: [null as number | null],
        dp: [null as number | null],
        adicao: [{ value: null as number | null, disabled: true }],
      }),
      oe: this.fb.group({
        esferico: [null as string | null],
        cilindrico: [null as string | null],
        eixo: [null as number | null],
        dnp: [null as number | null],
        altura: [null as number | null],
        dp: [null as number | null],
        adicao: [{ value: null as number | null, disabled: true }],
      }),
    }),
    armacao: this.fb.group({
      modelo: [''],
      cor: [''],
      medidas: [''],
      ponte: [null as number | null],
      horizontal: [null as number | null],
      vertical: [null as number | null],
      diagonalMaior: [null as number | null],
    }),
    observacoes: [''],
  });

  constructor(private readonly fb: FormBuilder) {}

  ngOnInit(): void {
    this.applyInitial();

    // Regra: Perto (esférico) = Longe (esférico) + Adição (por olho).
    this.wireAutoPertoFromAdicao('od');
    this.wireAutoPertoFromAdicao('oe');
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['initial'] && !changes['initial'].firstChange) {
      this.applyInitial();
    }
    if (changes['viewOnly']) {
      this.applyViewOnlyState();
    }
  }

  ngOnDestroy(): void {
    this.destroyed$.next();
    this.destroyed$.complete();
  }

  filtrarDioptrias(event: { query: string }): void {
    const q = normalizeQuery(event?.query ?? '');
    if (!q) {
      this.dioptriaSugestoes = this.dioptrias.slice(0, 40);
      return;
    }
    this.dioptriaSugestoes = this.dioptrias.filter((s) => normalizeQuery(s).includes(q)).slice(0, 40);
  }

  onCancel(): void {
    this.cancel.emit();
  }

  onSave(): void {
    const raw = this.form.getRawValue() as any;
    const model = toModel(raw);
    this.save.emit(model);
  }

  private applyInitial(): void {
    if (this.initial) {
      this.form.reset();
      this.form.patchValue(toFormModel(this.initial) as any);
      this.applyViewOnlyState();
      return;
    }
    this.form.reset({
      longe: { od: {}, oe: {} },
      perto: { od: {}, oe: {} },
      armacao: { modelo: '', cor: '', medidas: '' },
      observacoes: '',
    } as any);
    this.applyViewOnlyState();
  }

  private applyViewOnlyState(): void {
    if (this.viewOnly) {
      this.form.disable({ emitEvent: false });
    } else {
      this.form.enable({ emitEvent: false });
      // Reaplica campos que devem ficar desabilitados no modo edição
      this.form.get('longe.od.altura')?.disable({ emitEvent: false });
      this.form.get('longe.oe.altura')?.disable({ emitEvent: false });
      this.form.get('perto.od.adicao')?.disable({ emitEvent: false });
      this.form.get('perto.oe.adicao')?.disable({ emitEvent: false });
    }
  }

  private wireAutoPertoFromAdicao(eye: 'od' | 'oe'): void {
    const longeEsf = this.form.get(`longe.${eye}.esferico`);
    const longeAdd = this.form.get(`longe.${eye}.adicao`);
    const pertoEsf = this.form.get(`perto.${eye}.esferico`);

    if (!longeEsf || !longeAdd || !pertoEsf) return;

    merge(longeAdd.valueChanges, longeEsf.valueChanges)
      .pipe(takeUntil(this.destroyed$))
      .subscribe(() => {
        const esf = parseGrau(longeEsf.value);
        const add = parseGrau(longeAdd.value);

        if (esf === null || add === null) {
          // Se não tiver base completa, limpa para evitar valor "antigo" incorreto.
          pertoEsf.setValue(null, { emitEvent: false });
          return;
        }

        const perto = esf + add;
        pertoEsf.setValue(formatGrau(perto), { emitEvent: false });
      });
  }
}

function buildQuarterOptions(min: number, max: number): number[] {
  const out: number[] = [];
  for (let v = min; v <= max + 1e-9; v += 0.25) out.push(Number(v.toFixed(2)));
  return out;
}

function formatGrau(n: number): string {
  const s = n.toFixed(2).replace('.', ',');
  return s;
}

function normalizeQuery(s: string): string {
  return String(s ?? '')
    .trim()
    .replace(/\s+/g, '')
    .replace('.', ',')
    .toLowerCase();
}

function parseGrau(value: unknown): number | null {
  if (value === null || value === undefined) return null;
  if (typeof value === 'number') return Number.isFinite(value) ? value : null;
  const s = String(value).trim().replace(',', '.');
  if (!s) return null;
  const n = Number(s);
  return Number.isFinite(n) ? n : null;
}

function toFormModel(model: ReceitaModel): any {
  const mapCampos = (c: ReceitaCampos) => ({
    ...c,
    esferico: c.esferico === null ? null : formatGrau(c.esferico),
    cilindrico: c.cilindrico === null ? null : formatGrau(c.cilindrico),
    adicao: c.adicao === null ? null : formatGrau(c.adicao),
  });
  return {
    ...model,
    longe: { od: mapCampos(model.longe.od), oe: mapCampos(model.longe.oe) },
    perto: { od: mapCampos(model.perto.od), oe: mapCampos(model.perto.oe) },
  };
}

function toModel(raw: any): ReceitaModel {
  const mapCampos = (c: any): ReceitaCampos => ({
    esferico: parseGrau(c?.esferico),
    cilindrico: parseGrau(c?.cilindrico),
    eixo: c?.eixo ?? null,
    dnp: c?.dnp ?? null,
    adicao: parseGrau(c?.adicao),
    altura: c?.altura ?? null,
    dp: c?.dp ?? null,
  });

  return {
    longe: { od: mapCampos(raw?.longe?.od), oe: mapCampos(raw?.longe?.oe) },
    perto: { od: mapCampos(raw?.perto?.od), oe: mapCampos(raw?.perto?.oe) },
    armacao: raw?.armacao ?? undefined,
    observacoes: raw?.observacoes ?? undefined,
  };
}

