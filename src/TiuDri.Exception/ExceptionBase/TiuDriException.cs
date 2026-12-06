namespace TiuDri.Exception.ExceptionBase;

/// <summary>Base de todas as exceções conhecidas do sistema. O filtro da API converte em resposta HTTP.</summary>
public abstract class TiuDriException(string mensagem) : SystemException(mensagem)
{
    public abstract int StatusCode { get; }
    public virtual IReadOnlyList<string> ObterErros() => [Message];
}
