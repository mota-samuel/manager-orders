namespace TiuDri.Application.UseCases.Impressoras.TestarImpressora;

public class TestarImpressoraUseCase(
    IImpressoraRepository impressoras, IConfiguracaoRepository configuracoes, IServicoImpressao servico, IRelogio relogio)
    : ITestarImpressoraUseCase
{
    public async Task<ResponseImpressaoJson> Execute(int id)
    {
        var impressora = await impressoras.PorId(id) ?? throw new NotFoundException(MensagensDeErro.IMPRESSORA_NAO_ENCONTRADA);
        var cfg = await configuracoes.Obter();
        return await servico.ImprimirEm(impressora, Documentos.Teste(impressora, cfg.NomeLoja, relogio.Agora, cfg.Slogan), "Teste");
    }
}
