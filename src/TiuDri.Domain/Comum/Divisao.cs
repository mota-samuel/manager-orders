namespace TiuDri.Domain.Comum;

public record ParteDaDivisao(int Pessoas, decimal Valor);

/// <summary>Divide a conta entre N pessoas sem perder centavo: 100,00 / 3 = 2 x 33,33 + 1 x 33,34.</summary>
public static class Divisao
{
    public const int MaximoPessoas = 50;

    public static IReadOnlyList<ParteDaDivisao> Dividir(decimal total, int pessoas)
    {
        if (pessoas < 1 || total <= 0) return [];
        var centavos = (long)Math.Round(total * 100);
        var baseCentavos = centavos / pessoas;
        var sobra = (int)(centavos - baseCentavos * pessoas);
        var partes = new List<ParteDaDivisao>();
        if (pessoas - sobra > 0) partes.Add(new(pessoas - sobra, baseCentavos / 100m));
        if (sobra > 0) partes.Add(new(sobra, (baseCentavos + 1) / 100m));
        return partes;
    }
}
