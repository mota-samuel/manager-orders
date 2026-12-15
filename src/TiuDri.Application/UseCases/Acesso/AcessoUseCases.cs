using System.Security.Cryptography;

namespace TiuDri.Application.UseCases.Acesso;

public record ResultadoEntrada(ResponseSituacaoAcessoJson Situacao, string Token);

public interface IInfoAcessoUseCase { Task<ResponseInfoAcessoJson> Execute(bool local); }
public interface IEntrarUseCase
{
    Task<ResultadoEntrada> Execute(RequestEntrarJson request, string? tokenAtual, string? ip, string? userAgent, bool local);
}
public interface ISituacaoAcessoUseCase { Task<ResponseSituacaoAcessoJson> Execute(string? token); }
public interface ISairUseCase { Task Execute(string? token); }
public interface IListarPedidosAcessoUseCase { Task<List<ResponsePedidoAcessoJson>> Execute(); }
public interface IResponderPedidoAcessoUseCase { Task Execute(int id, bool aprovar); }

internal static class Aprovadores
{
    public const string PorPin = "PIN";
    public const string ComputadorDoCaixa = "Computador do caixa";

    /// <summary>
    /// O computador do caixa aprova qualquer um. Um gerente aprova equipe e caixa, mas não outro gerente:
    /// senão um celular gerente perdido abriria a porta para quem quisesse.
    /// </summary>
    public static bool PodeAprovar(IUsuarioLogado usuario, Dispositivo pedido) =>
        usuario.Local || (usuario.Gerente && pedido.Nivel != NivelAcesso.Gerente);
}

/// <summary>Tela de entrada: os nomes cadastrados (sem telefone: a rede é a mesma dos clientes).</summary>
public class InfoAcessoUseCase(IPessoaRepository pessoas) : IInfoAcessoUseCase
{
    public async Task<ResponseInfoAcessoJson> Execute(bool local) =>
        new(local, (await pessoas.Listar()).Where(p => p.Ativa).Select(p => new ResponsePessoaAcessoJson(p.Id, p.Nome, p.TemPin)).ToList());
}

/// <summary>
/// Aparelho novo escolhe o nome. Computador do caixa: entra direto. PIN certo (caixa/gerente): entra direto.
/// Sem PIN: o aparelho fica pendente até o caixa (ou um gerente) aprovar.
/// </summary>
public class EntrarUseCase(IPessoaRepository pessoas, IDispositivoRepository dispositivos, IUnitOfWork unitOfWork,
    IRelogio relogio, INotificador notificador) : IEntrarUseCase
{
    public async Task<ResultadoEntrada> Execute(RequestEntrarJson request, string? tokenAtual, string? ip, string? userAgent, bool local)
    {
        var pessoa = await pessoas.PorId(request.PessoaId);
        if (pessoa is not { Ativa: true }) throw new NotFoundException(MensagensDeErro.PESSOA_NAO_ENCONTRADA);
        var agora = relogio.Agora;

        string? aprovadoPor = null;
        if (local) aprovadoPor = Aprovadores.ComputadorDoCaixa;
        else if (!string.IsNullOrWhiteSpace(request.Pin) && pessoa.TemPin)
        {
            switch (pessoa.ConferirPin(request.Pin, agora))
            {
                case ResultadoPin.Certo:
                    aprovadoPor = Aprovadores.PorPin;
                    break;
                case ResultadoPin.Errado:
                    await unitOfWork.Commit();   // guarda a tentativa errada
                    throw new RegraDeNegocioException(string.Format(MensagensDeErro.PIN_ERRADO, pessoa.TentativasRestantes));
                default:
                    await unitOfWork.Commit();
                    throw new RegraDeNegocioException(MensagensDeErro.PIN_BLOQUEADO);
            }
        }

        // O mesmo navegador entrando de novo (outro nome, pedido expirado): o registro antigo sai.
        if (!string.IsNullOrEmpty(tokenAtual) && await dispositivos.PorTokenParaAlterar(tokenAtual) is { } antigo)
            dispositivos.Remover(antigo);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var dispositivo = Dispositivo.DaPessoa(pessoa, token, ip, userAgent, agora, aprovadoPor);
        await dispositivos.Adicionar(dispositivo);
        await unitOfWork.Commit();
        if (aprovadoPor is null) notificador.Publicar(Eventos.Acessos);
        return new(SituacaoAcessoUseCase.Descrever(dispositivo, agora), token);
    }
}

/// <summary>O celular que pediu acesso pergunta de tempos em tempos se já foi aprovado.</summary>
public class SituacaoAcessoUseCase(IDispositivoRepository dispositivos, IRelogio relogio) : ISituacaoAcessoUseCase
{
    public async Task<ResponseSituacaoAcessoJson> Execute(string? token)
    {
        if (string.IsNullOrEmpty(token) || await dispositivos.PorToken(token) is not { } d) return new("Nenhum");
        if (!d.Ativo) return new("Recusado", d.Nome);
        return Descrever(d, relogio.Agora);
    }

    internal static ResponseSituacaoAcessoJson Descrever(Dispositivo d, DateTime agora) =>
        new(d.Expirado(agora) ? "Expirado" : d.Situacao.ToString(), d.Nome);
}

/// <summary>"Sair / trocar de usuário": o aparelho esquece quem estava usando.</summary>
public class SairUseCase(IDispositivoRepository dispositivos, IUnitOfWork unitOfWork) : ISairUseCase
{
    public async Task Execute(string? token)
    {
        if (string.IsNullOrEmpty(token) || await dispositivos.PorTokenParaAlterar(token) is not { } d) return;
        dispositivos.Remover(d);
        await unitOfWork.Commit();
    }
}

public class ListarPedidosAcessoUseCase(IDispositivoRepository dispositivos, IUsuarioLogado usuario, IRelogio relogio)
    : IListarPedidosAcessoUseCase
{
    public async Task<List<ResponsePedidoAcessoJson>> Execute()
    {
        var agora = relogio.Agora;
        return (await dispositivos.Pendentes()).Where(d => d.Pendente(agora))
            .Select(d => new ResponsePedidoAcessoJson(d.Id, d.Nome, d.Nivel.ParaComunicacao(), d.UserAgent, d.PedidoEm ?? d.CriadoEm,
                Aprovadores.PodeAprovar(usuario, d)))
            .ToList();
    }
}

public class ResponderPedidoAcessoUseCase(IDispositivoRepository dispositivos, IUsuarioLogado usuario, IUnitOfWork unitOfWork,
    IRelogio relogio, INotificador notificador) : IResponderPedidoAcessoUseCase
{
    public async Task Execute(int id, bool aprovar)
    {
        var d = await dispositivos.PorId(id) ?? throw new NotFoundException(MensagensDeErro.APARELHO_NAO_ENCONTRADO);
        if (!Aprovadores.PodeAprovar(usuario, d)) throw new AcessoNegadoException(MensagensDeErro.SO_CAIXA_APROVA_GERENTE);
        if (aprovar) d.Aprovar(usuario.Local ? Aprovadores.ComputadorDoCaixa : usuario.Obter().Nome, relogio.Agora);
        else d.Recusar();
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Acessos);   // some o aviso nos outros aparelhos que podiam aprovar
    }
}
