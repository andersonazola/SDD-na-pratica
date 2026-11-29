using CardPlay.Domain.Excecoes;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CardPlay.Api.Tratamento;

public class TratadorExcecoes : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, titulo, detalhe) = exception switch
        {
            RecargaInvalidaException
                or NomeTitularInvalidoException
                or SaldoInsuficienteException
                or ProdutoIndisponivelException
                => (StatusCodes.Status400BadRequest, "Requisição inválida", exception.Message),
            CartaoNaoEncontradoException
                or ProdutoNaoEncontradoException
                => (StatusCodes.Status404NotFound, "Recurso não encontrado", exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno", "Não foi possível concluir a operação. Tente novamente.")
        };

        var problema = new ProblemDetails
        {
            Status = status,
            Title = titulo,
            Detail = detalhe,
            Type = status == StatusCodes.Status500InternalServerError ? "ErroInterno" : exception.GetType().Name
        };

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problema, cancellationToken);
        return true;
    }
}
