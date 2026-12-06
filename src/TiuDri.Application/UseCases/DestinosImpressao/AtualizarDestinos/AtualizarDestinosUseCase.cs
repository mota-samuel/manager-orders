namespace TiuDri.Application.UseCases.DestinosImpressao.AtualizarDestinos;

public class AtualizarDestinosUseCase(
    IDestinoImpressaoRepository destinos, IImpressoraRepository impressoras, IUnitOfWork unitOfWork) : IAtualizarDestinosUseCase
{
    public async Task Execute(IReadOnlyList<RequestDestinoImpressaoJson> request)
    {
        var validador = new DestinoImpressaoValidator();
        foreach (var r in request) validador.ValidarOuLancar(r);

        var idsValidos = (await impressoras.Listar()).Select(i => i.Id).ToHashSet();
        if (request.Any(r => r.ImpressoraId is { } id && !idsValidos.Contains(id)))
            throw new RegraDeNegocioException(MensagensDeErro.IMPRESSORA_INVALIDA);

        foreach (var r in request)
        {
            var destino = await destinos.PorTipo(r.Tipo.ParaDominio());
            if (destino is null) await destinos.Adicionar(new DestinoImpressao(r.Tipo.ParaDominio(), r.ImpressoraId, r.Copias));
            else destino.Definir(r.ImpressoraId, r.Copias);
        }
        await unitOfWork.Commit();
    }
}
