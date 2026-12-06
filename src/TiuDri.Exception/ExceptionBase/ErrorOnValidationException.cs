namespace TiuDri.Exception.ExceptionBase;

/// <summary>Dados enviados inválidos (falha de validação da requisição).</summary>
public class ErrorOnValidationException(IReadOnlyList<string> erros) : TiuDriException(string.Join(" ", erros))
{
    public IReadOnlyList<string> Erros { get; } = erros;
    public override int StatusCode => 400;
    public override IReadOnlyList<string> ObterErros() => Erros;
}
