using System.Text.Json;

namespace APPVendas.Application.Contracts.Vendas;

public sealed record ReceitaVendaDto(
    int Id,
    DateTime DataCadastro,
    JsonElement Model
);

public sealed record UpsertReceitaVendaRequest(
    JsonElement Model
);

