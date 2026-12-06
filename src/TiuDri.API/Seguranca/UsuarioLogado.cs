using TiuDri.Domain.Entities;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.API.Seguranca;

/// <summary>Guarda o aparelho identificado pelo middleware durante a requisição.</summary>
public class UsuarioLogado : IUsuarioLogado
{
    private Dispositivo? _dispositivo;

    public void Definir(Dispositivo dispositivo) => _dispositivo = dispositivo;

    public Dispositivo Obter() => _dispositivo ?? throw new NaoAutorizadoException(MensagensDeErro.APARELHO_NAO_IDENTIFICADO);
}
