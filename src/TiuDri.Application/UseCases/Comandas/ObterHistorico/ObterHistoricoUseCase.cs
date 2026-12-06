namespace TiuDri.Application.UseCases.Comandas.ObterHistorico;

/// <summary>Contas fechadas e canceladas de um dia, com totais por forma de pagamento.</summary>
public class ObterHistoricoUseCase(IComandaRepository comandas, IRelogio relogio) : IObterHistoricoUseCase
{
    public async Task<ResponseHistoricoJson> Execute(DateOnly? data)
    {
        var dia = data ?? DateOnly.FromDateTime(relogio.Agora);
        var inicio = dia.ToDateTime(TimeOnly.MinValue);
        var lista = await comandas.EncerradasEntre(inicio, inicio.AddDays(1));
        var fechadas = lista.Where(c => c.Status == StatusComanda.Fechada).ToList();

        return new ResponseHistoricoJson(
            dia,
            fechadas.Sum(c => c.Total),
            fechadas.Count,
            lista.Count(c => c.Status == StatusComanda.Cancelada),
            fechadas.SelectMany(c => c.Pagamentos).GroupBy(p => p.Forma)
                .Select(g => new ResponseTotalPorFormaJson(g.Key.ParaComunicacao(), g.Sum(p => p.Valor))).ToList(),
            lista.OrderByDescending(c => c.FechadaEm ?? c.CanceladaEm).Select(c => c.ParaResumo()).ToList());
    }
}
