namespace APPVendas.Application.Contracts.Lojas;

public sealed record LojaDto(
    int Id,
    string Cnpj,
    string Fantasia,
    string RazaoSocial,
    string Celular,
    string Endereco
);

public sealed record CreateLojaRequest(
    string Cnpj,
    string Fantasia,
    string RazaoSocial,
    string Celular,
    string Endereco
);

public sealed record UpdateLojaRequest(
    string Cnpj,
    string Fantasia,
    string RazaoSocial,
    string Celular,
    string Endereco
);

