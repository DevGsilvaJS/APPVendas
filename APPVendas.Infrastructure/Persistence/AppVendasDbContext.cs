using APPVendas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Persistence;

public class AppVendasDbContext : DbContext
{
    public AppVendasDbContext(DbContextOptions<AppVendasDbContext> options) : base(options)
    {
    }

    public DbSet<Pessoa> Pessoas => Set<Pessoa>();
    public DbSet<Telefone> Telefones => Set<Telefone>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<PedidoItem> PedidoItens => Set<PedidoItem>();
    public DbSet<Receita> Receitas => Set<Receita>();
    public DbSet<Dioptria> Dioptrias => Set<Dioptria>();
    public DbSet<MeioPagamento> MeiosPagamento => Set<MeioPagamento>();
    public DbSet<FormaPagamento> FormasPagamento => Set<FormaPagamento>();
    public DbSet<VendaPedido> VendasPedido => Set<VendaPedido>();
    public DbSet<CaixaMovimentacao> CaixaMovimentacoes => Set<CaixaMovimentacao>();
    public DbSet<Loja> Lojas => Set<Loja>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Pessoa>(entity =>
        {
            entity.ToTable("TB_PES_PESSOA");
            entity.HasKey(e => e.PesId);
            entity.Property(e => e.PesId).HasColumnName("PESID");
            entity.Property(e => e.PesNome).HasColumnName("PESNOME");
            entity.Property(e => e.PesCelular).HasColumnName("PESCELULAR").HasMaxLength(30);
            entity.Property(e => e.PesDataNascimento).HasColumnName("PESDTNASC");
            entity.HasIndex(e => e.PesNome).IsUnique();
        });

        modelBuilder.Entity<Telefone>(entity =>
        {
            entity.ToTable("TB_TEL_TELEFONE");
            entity.HasKey(e => e.TelId);
            entity.Property(e => e.TelId).HasColumnName("TELID");
            entity.Property(e => e.PesId).HasColumnName("PESID");
            entity.Property(e => e.TelDdd).HasColumnName("TELDDD");
            entity.Property(e => e.TelNumero).HasColumnName("TELNUMERO");

            entity.HasOne(e => e.Pessoa)
                .WithMany(e => e.Telefones)
                .HasForeignKey(e => e.PesId);
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("TB_CLI_CLIENTE");
            entity.HasKey(e => e.CliId);
            entity.Property(e => e.CliId).HasColumnName("CLIID");
            entity.Property(e => e.PesId).HasColumnName("PESID");
            entity.Property(e => e.CliDataCadastro).HasColumnName("CLIDATACADASTRO");

            entity.HasOne(e => e.Pessoa)
                .WithMany(e => e.Clientes)
                .HasForeignKey(e => e.PesId);
        });

        modelBuilder.Entity<Pedido>(entity =>
        {
            entity.ToTable("TB_PED_PEDIDO");
            entity.HasKey(e => e.PedId);
            entity.Property(e => e.PedId).HasColumnName("PEDID");
            entity.Property(e => e.PesId).HasColumnName("PESID");
            entity.Property(e => e.PedNumero).HasColumnName("PEDNUMERO");
            entity.Property(e => e.PedStatus).HasColumnName("PEDSTATUS");
            entity.Property(e => e.PedDataCadastro).HasColumnName("PEDDATACADASTRO");
            entity.Property(e => e.PedValor).HasColumnName("PEDVALOR").HasPrecision(10, 2);
            entity.Property(e => e.PedDesconto).HasColumnName("PEDDESCONTO").HasPrecision(10, 2);
            entity.Property(e => e.PedValorLiquido).HasColumnName("PEDVALORLIQUIDO").HasPrecision(10, 2);
            entity.Property(e => e.PedObservacao).HasColumnName("PEDOBSERVACAO").HasMaxLength(252);
            entity.Property(e => e.PedDtEntrega).HasColumnName("PEDDTENTREGA");

            entity.HasOne(e => e.Pessoa)
                .WithMany(e => e.Pedidos)
                .HasForeignKey(e => e.PesId);
        });

        modelBuilder.Entity<PedidoItem>(entity =>
        {
            entity.ToTable("TB_PIT_PEDIDOITEM");
            entity.HasKey(e => e.PitId);
            entity.Property(e => e.PitId).HasColumnName("PITID");
            entity.Property(e => e.PedId).HasColumnName("PEDID");
            entity.Property(e => e.PitDescricao).HasColumnName("PITDESCRICAO").HasMaxLength(150);
            entity.Property(e => e.PitQtd).HasColumnName("PITQTD");
            entity.Property(e => e.PitValorUnitario).HasColumnName("PITVALORUNITARIO").HasPrecision(10, 2);
            entity.Property(e => e.PitValorTotal).HasColumnName("PITVALORTOTAL").HasPrecision(10, 2);
            entity.Property(e => e.PitEntregue).HasColumnName("PITENTREGUE");

            entity.HasOne(e => e.Pedido)
                .WithMany(e => e.Itens)
                .HasForeignKey(e => e.PedId);
        });

        modelBuilder.Entity<Receita>(entity =>
        {
            entity.ToTable("TB_REC_RECEITA");
            entity.HasKey(e => e.RecId);
            entity.Property(e => e.RecId).HasColumnName("RECID");
            entity.Property(e => e.PesId).HasColumnName("PESID");
            entity.Property(e => e.PedId).HasColumnName("PEDID");
            entity.Property(e => e.RecData).HasColumnName("RECDATA");
            entity.Property(e => e.RecDataCadastro).HasColumnName("RECDATACADASTRO");
            entity.Property(e => e.RecJson).HasColumnName("RECJSON");

            entity.HasOne(e => e.Pessoa)
                .WithMany(e => e.Receitas)
                .HasForeignKey(e => e.PesId);

            entity.HasOne(e => e.Pedido)
                .WithMany(e => e.Receitas)
                .HasForeignKey(e => e.PedId);
        });

        modelBuilder.Entity<Dioptria>(entity =>
        {
            entity.ToTable("TB_DIO_DIOPTRIA");
            entity.HasKey(e => e.DioId);
            entity.Property(e => e.DioId).HasColumnName("DIOID");
            entity.Property(e => e.RecId).HasColumnName("RECID");
            entity.Property(e => e.RecOlho).HasColumnName("RECOLHO").HasMaxLength(2);
            entity.Property(e => e.RecEsf).HasColumnName("RECESF").HasPrecision(5, 2);
            entity.Property(e => e.RecCil).HasColumnName("RECCIL").HasPrecision(5, 2);
            entity.Property(e => e.RecEixo).HasColumnName("RECEIXO");
            entity.Property(e => e.RecAltura).HasColumnName("RECALTURA");
            entity.Property(e => e.RecDnp).HasColumnName("RECDNP").HasPrecision(5, 2);

            entity.HasOne(e => e.Receita)
                .WithMany(e => e.Dioptrias)
                .HasForeignKey(e => e.RecId);
        });

        modelBuilder.Entity<MeioPagamento>(entity =>
        {
            entity.ToTable("TB_MPG_MEIOPAGAMENTO");
            entity.HasKey(e => e.MpgId);
            entity.Property(e => e.MpgId).HasColumnName("MPGID");
            entity.Property(e => e.MpgDescricao).HasColumnName("MPGDESCRICAO");
            entity.Property(e => e.MpgStatus).HasColumnName("MPGSTATUS");
            entity.HasIndex(e => e.MpgDescricao).IsUnique();
        });

        modelBuilder.Entity<FormaPagamento>(entity =>
        {
            entity.ToTable("TB_FPG_FORMAPAGAMENTO");
            entity.HasKey(e => e.FpgId);
            entity.Property(e => e.FpgId).HasColumnName("FPGID");
            entity.Property(e => e.MpgId).HasColumnName("MPGID");
            entity.Property(e => e.FpgDescricao).HasColumnName("FPGDESCRICAO");
            entity.Property(e => e.FpgNumeroParcela).HasColumnName("FPGNUMEROPARCELA");
            entity.Property(e => e.FpgStatus).HasColumnName("FPGSTATUS");
            entity.HasIndex(e => new { e.MpgId, e.FpgDescricao, e.FpgNumeroParcela }).IsUnique();

            entity.HasOne(e => e.MeioPagamento)
                .WithMany(e => e.FormasPagamento)
                .HasForeignKey(e => e.MpgId);
        });

        modelBuilder.Entity<VendaPedido>(entity =>
        {
            entity.ToTable("TB_VPE_VENDAPEDIDO");
            entity.HasKey(e => e.VpeId);
            entity.Property(e => e.VpeId).HasColumnName("VPEID");
            entity.Property(e => e.PedId).HasColumnName("PEDID");
            entity.Property(e => e.FpgId).HasColumnName("FPGID");
            entity.Property(e => e.VpeStatus).HasColumnName("VPESTATUS").HasMaxLength(1);
            entity.Property(e => e.VpeDataCadastro).HasColumnName("VPEDATACADASTRO");
            entity.Property(e => e.VpeValor).HasColumnName("VPEVALOR").HasPrecision(10, 2);

            entity.HasOne(e => e.Pedido)
                .WithMany(e => e.Vendas)
                .HasForeignKey(e => e.PedId);

            entity.HasOne(e => e.FormaPagamento)
                .WithMany(e => e.Vendas)
                .HasForeignKey(e => e.FpgId);
        });

        modelBuilder.Entity<CaixaMovimentacao>(entity =>
        {
            entity.ToTable("TB_CXM_CAIXAMOVIMENTACAO");
            entity.HasKey(e => e.CxmId);
            entity.Property(e => e.CxmId).HasColumnName("CXMID");
            entity.Property(e => e.CxmData).HasColumnName("CXMDATA");
            entity.Property(e => e.CxmTipo).HasColumnName("CXMTIPO").HasMaxLength(1);
            entity.Property(e => e.CxmValor).HasColumnName("CXMVALOR").HasPrecision(10, 2);
            entity.Property(e => e.PedId).HasColumnName("PEDID");
            entity.Property(e => e.MpgId).HasColumnName("MPGID");
            entity.Property(e => e.CxmObservacao).HasColumnName("CXMOBSERVACAO").HasMaxLength(252);
            entity.Property(e => e.CxmDataCadastro).HasColumnName("CXMDATACADASTRO");

            entity.HasIndex(e => e.CxmData);
            entity.HasIndex(e => e.PedId);
            entity.HasIndex(e => e.MpgId);

            entity.HasOne(e => e.Pedido)
                .WithMany()
                .HasForeignKey(e => e.PedId);

            entity.HasOne(e => e.MeioPagamento)
                .WithMany()
                .HasForeignKey(e => e.MpgId);
        });

        modelBuilder.Entity<Loja>(entity =>
        {
            entity.ToTable("TB_LOJ_LOJA");
            entity.HasKey(e => e.LojId);
            entity.Property(e => e.LojId).HasColumnName("LOJID");
            entity.Property(e => e.LojCnpj).HasColumnName("LOJCNPJ").HasMaxLength(14);
            entity.Property(e => e.LojFantasia).HasColumnName("LOJFANTASIA").HasMaxLength(120);
            entity.Property(e => e.LojRazaoSocial).HasColumnName("LOJRAZAOSOCIAL").HasMaxLength(150);
            entity.Property(e => e.LojCelular).HasColumnName("LOJCELULAR").HasMaxLength(20);
            entity.Property(e => e.LojEndereco).HasColumnName("LOJENDERECO").HasMaxLength(200);
            entity.Property(e => e.LojDataCadastro).HasColumnName("LOJDATACADASTRO");
        });
    }
}

