using TiuDri.Application.UseCases.Impressoras.ListarImpressoras;

namespace TiuDri.Application.UseCases.Impressoras.CriarImpressora;

public class CriarImpressoraUseCase(IImpressoraRepository impressoras, IUnitOfWork unitOfWork) : ICriarImpressoraUseCase
{
    public async Task<ResponseImpressoraJson> Execute(RequestImpressoraJson request)
    {
        new ImpressoraValidator().ValidarOuLancar(request);
        var impressora = new Impressora(request.Nome!, request.Tipo.ParaDominio(), request.Destino!, request.Colunas, request.RemoverAcentos, request.CortarPapel, request.ModoGenerico);
        await impressoras.Adicionar(impressora);
        await unitOfWork.Commit();
        return impressora.ParaResposta();
    }
}
