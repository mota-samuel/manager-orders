namespace TiuDri.Communication.Requests;

/// <summary>
/// <paramref name="ValorTroca"/>: quanto o ingrediente vale numa troca (referência para o atendente).
/// <paramref name="DescontoAoTirar"/>: quanto o lanche fica mais barato por unidade tirada (vazio = não muda).
/// </summary>
public record RequestIngredienteJson(string? Nome, decimal? ValorTroca = null, decimal? DescontoAoTirar = null);
