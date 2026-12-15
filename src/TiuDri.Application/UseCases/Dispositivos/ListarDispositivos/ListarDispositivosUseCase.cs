namespace TiuDri.Application.UseCases.Dispositivos.ListarDispositivos;

/// <summary>Aparelhos liberados (pedidos de acesso pendentes aparecem no aviso de aprovação, não aqui).</summary>
public class ListarDispositivosUseCase(IDispositivoRepository repositorio) : IListarDispositivosUseCase
{
    public async Task<List<ResponseDispositivoDetalheJson>> Execute() =>
        (await repositorio.Listar()).Where(d => d.Situacao == SituacaoAparelho.Aprovado).OrderBy(d => d.Nome)
            .Select(d => new ResponseDispositivoDetalheJson(d.Id, d.Nome, d.IpPrimeiroAcesso, d.UserAgent, d.CriadoEm, d.Ativo,
                d.Nivel.ParaComunicacao(), d.PessoaId, d.UltimoAcesso ?? d.AprovadoEm, d.AprovadoPor))
            .ToList();
}
