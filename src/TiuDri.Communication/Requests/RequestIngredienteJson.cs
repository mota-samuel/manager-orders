namespace TiuDri.Communication.Requests;

/// <summary><paramref name="ValorTroca"/>: quanto o ingrediente vale numa troca (referência para o atendente).</summary>
public record RequestIngredienteJson(string? Nome, decimal? ValorTroca = null);
