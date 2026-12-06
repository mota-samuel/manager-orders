namespace TiuDri.Application.UseCases.Impressoras.ListarImpressoras;

public class ListarImpressorasUseCase(IImpressoraRepository impressoras) : IListarImpressorasUseCase
{
    public async Task<List<ResponseImpressoraJson>> Execute() =>
        (await impressoras.Listar()).OrderBy(i => i.Nome).Select(i => i.ParaResposta()).ToList();
}

internal static class ImpressoraMapper
{
    public static ResponseImpressoraJson ParaResposta(this Impressora i) =>
        new(i.Id, i.Nome, i.Tipo.ParaComunicacao(), i.Destino, i.Colunas, i.RemoverAcentos, i.CortarPapel, i.ModoGenerico);
}
