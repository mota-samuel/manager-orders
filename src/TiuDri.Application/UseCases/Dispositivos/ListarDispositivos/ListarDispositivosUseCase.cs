namespace TiuDri.Application.UseCases.Dispositivos.ListarDispositivos;

public class ListarDispositivosUseCase(IDispositivoRepository repositorio) : IListarDispositivosUseCase
{
    public async Task<List<ResponseDispositivoDetalheJson>> Execute() =>
        (await repositorio.Listar()).OrderBy(d => d.Nome)
            .Select(d => new ResponseDispositivoDetalheJson(d.Id, d.Nome, d.IpPrimeiroAcesso, d.UserAgent, d.CriadoEm, d.Ativo, d.Nivel.ParaComunicacao()))
            .ToList();
}
