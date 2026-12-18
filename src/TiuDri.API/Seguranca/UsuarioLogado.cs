using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.API.Seguranca;

/// <summary>Guarda o aparelho identificado pelo middleware durante a requisição.</summary>
public class UsuarioLogado : IUsuarioLogado
{
    private Dispositivo? _dispositivo;

    public void Definir(Dispositivo dispositivo, bool local)
    {
        _dispositivo = dispositivo;
        Local = local;
    }

    public bool Local { get; private set; }
    // O nível vem de quem entrou (gerente e caixa entram com PIN). O computador do caixa não é gerente por si só.
    public bool Gerente => _dispositivo?.Nivel == NivelAcesso.Gerente;
    public bool Caixa => _dispositivo?.Nivel is NivelAcesso.Caixa or NivelAcesso.Gerente;

    public Dispositivo Obter() => _dispositivo ?? throw new NaoAutorizadoException(MensagensDeErro.APARELHO_NAO_IDENTIFICADO);
}
