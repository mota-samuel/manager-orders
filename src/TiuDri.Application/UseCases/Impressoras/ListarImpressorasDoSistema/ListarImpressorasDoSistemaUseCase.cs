namespace TiuDri.Application.UseCases.Impressoras.ListarImpressorasDoSistema;

/// <summary>Impressoras instaladas no Windows e portas COM (Bluetooth/serial), para escolher na configuração.</summary>
public class ListarImpressorasDoSistemaUseCase(IImpressorasDoSistema sistema) : IListarImpressorasDoSistemaUseCase
{
    public ResponseImpressorasDoSistemaJson Execute() =>
        new(sistema.Disponivel, sistema.Disponivel ? sistema.Listar() : [], sistema.ListarPortasSerie());
}
