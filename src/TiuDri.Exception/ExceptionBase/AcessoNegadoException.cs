namespace TiuDri.Exception.ExceptionBase;

/// <summary>Aparelho identificado, mas sem permissão (ex.: tela só para o gerente).</summary>
public class AcessoNegadoException(string mensagem) : TiuDriException(mensagem)
{
    public override int StatusCode => 403;
}
