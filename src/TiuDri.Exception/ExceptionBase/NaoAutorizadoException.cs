namespace TiuDri.Exception.ExceptionBase;

/// <summary>Aparelho não identificado ou bloqueado.</summary>
public class NaoAutorizadoException(string mensagem) : TiuDriException(mensagem)
{
    public override int StatusCode => 401;
}
