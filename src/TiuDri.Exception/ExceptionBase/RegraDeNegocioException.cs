namespace TiuDri.Exception.ExceptionBase;

/// <summary>Operação que viola uma regra do negócio (ex.: fechar comanda com itens não enviados).</summary>
public class RegraDeNegocioException(string mensagem) : TiuDriException(mensagem)
{
    public override int StatusCode => 422;
}
