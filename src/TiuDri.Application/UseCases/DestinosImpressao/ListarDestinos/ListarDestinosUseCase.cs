namespace TiuDri.Application.UseCases.DestinosImpressao.ListarDestinos;

/// <summary>Para cada tipo de documento, a impressora escolhida (todos os tipos aparecem, mesmo sem configuração).</summary>
public class ListarDestinosUseCase(IDestinoImpressaoRepository destinos) : IListarDestinosUseCase
{
    public async Task<List<ResponseDestinoImpressaoJson>> Execute()
    {
        var salvos = await destinos.Listar();
        return Enum.GetValues<TipoDocumento>().Select(t =>
        {
            var d = salvos.FirstOrDefault(x => x.Tipo == t);
            return new ResponseDestinoImpressaoJson(t.ParaComunicacao(), Rotulos.De(t), d?.ImpressoraId, d?.Copias ?? 1);
        }).ToList();
    }
}
