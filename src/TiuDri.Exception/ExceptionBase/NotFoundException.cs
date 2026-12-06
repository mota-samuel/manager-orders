namespace TiuDri.Exception.ExceptionBase;

public class NotFoundException(string mensagem) : TiuDriException(mensagem)
{
    public override int StatusCode => 404;
}
