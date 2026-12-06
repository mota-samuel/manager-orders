namespace TiuDri.Application.UseCases.Impressoras.ExcluirImpressora;

/// <summary>Os documentos que saíam nela ficam sem impressora.</summary>
public class ExcluirImpressoraUseCase(IImpressoraRepository impressoras, IUnitOfWork unitOfWork) : IExcluirImpressoraUseCase
{
    public async Task Execute(int id)
    {
        var impressora = await impressoras.PorId(id);
        if (impressora is null) return;
        impressoras.Remover(impressora);
        await unitOfWork.Commit();
    }
}
