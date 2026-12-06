using FluentValidation;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Application.Validacao;

public static class ValidacaoExtensions
{
    /// <summary>Valida a requisição e lança <see cref="ErrorOnValidationException"/> com todas as mensagens.</summary>
    public static void ValidarOuLancar<T>(this IValidator<T> validador, T requisicao)
    {
        var resultado = validador.Validate(requisicao);
        if (!resultado.IsValid)
            throw new ErrorOnValidationException(resultado.Errors.Select(e => e.ErrorMessage).Distinct().ToList());
    }
}
