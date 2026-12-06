using TiuDri.Application.UseCases.Impressoras.CriarImpressora;
using TiuDri.Application.UseCases.Impressoras.ListarImpressoras;

namespace TiuDri.Application.UseCases.Impressoras.AtualizarImpressora;

public class AtualizarImpressoraUseCase(IImpressoraRepository impressoras, IUnitOfWork unitOfWork) : IAtualizarImpressoraUseCase
{
    public async Task<ResponseImpressoraJson> Execute(int id, RequestImpressoraJson request)
    {
        new ImpressoraValidator().ValidarOuLancar(request);
        var impressora = await impressoras.PorId(id) ?? throw new NotFoundException(MensagensDeErro.IMPRESSORA_NAO_ENCONTRADA);
        impressora.Atualizar(request.Nome!, request.Tipo.ParaDominio(), request.Destino!, request.Colunas, request.RemoverAcentos, request.CortarPapel, request.ModoGenerico);
        await unitOfWork.Commit();
        return impressora.ParaResposta();
    }
}
