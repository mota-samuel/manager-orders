namespace TiuDri.Communication.Requests;

public record RequestCategoriaJson(string? Nome, int Ordem, bool Ativo = true, bool Bebida = false);
